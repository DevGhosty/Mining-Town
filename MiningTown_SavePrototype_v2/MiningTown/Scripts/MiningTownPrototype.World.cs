using System;
using System.Collections.Generic;
using UnityEngine;

namespace MiningTown
{
    public sealed partial class MiningTownPrototype
    {
        public Material worldMaterial;
        [SerializeField, Range(1f, 2f)] private float roadSpeedMultiplier = 1.2f;
        [Tooltip("Extra flat road cubes, for paths using a different material.")]
        [SerializeField] private List<MeshRenderer> extraRoads = new List<MeshRenderer>();
        [SerializeField, HideInInspector] private Material roadMaterial;
        private readonly List<MeshRenderer> roads = new List<MeshRenderer>();
        [SerializeField, HideInInspector] private bool editable = false;
        [SerializeField, HideInInspector] private Transform player;
        [SerializeField, HideInInspector] private Transform ground, river, bridge, mineCliff;
        public bool IsEditableScene { get { return editable; } }
        [SerializeField, HideInInspector] private Camera sceneCamera;
        private readonly List<Material> materials = new List<Material>();
        [SerializeField, HideInInspector] private List<GameObject> bundles = new List<GameObject>();
        [SerializeField, HideInInspector] private List<HouseView> houses = new List<HouseView>();
        [SerializeField, HideInInspector] private GameObject brokenBridge, fixedBridge;
        private Material timber, slate, gold, cream, foliage, stone, damagedWall;
        [Serializable]
        private sealed class HouseView
        {
            public string Id;
            public Transform Root;
            public Material DamagedWall;
            [NonSerialized] public BuildingDefinition Definition;
            public Renderer Wall;
            public Material RestoredWall;
            public GameObject Broken, Restored;
            [NonSerialized] public SpriteRenderer OldPicture, NewPicture;
            [NonSerialized] public Sprite RestoredPicture, LitPicture;
        }

        private void Awake()
        {
            WorldLayout.ResetLayout();
            if (!editable)
            {
                return;
            }
            WorldLayout.MinX = ground.position.x - ground.lossyScale.x / 2 + 1;
            WorldLayout.MaxX = ground.position.x + ground.lossyScale.x / 2 - 1;
            WorldLayout.MinZ = ground.position.z - ground.lossyScale.z / 2 + 1;
            WorldLayout.MaxZ = ground.position.z + ground.lossyScale.z / 2 - 1;
            WorldLayout.RiverSouth = river.position.z - river.lossyScale.z / 2;
            WorldLayout.RiverNorth = river.position.z + river.lossyScale.z / 2;
            WorldLayout.BridgeX = bridge.position.x;
            WorldLayout.BridgeApproachZ = WorldLayout.RiverSouth - 1.5f;
            WorldLayout.BridgeHalfWidth = 1.5f * bridge.lossyScale.x;
            WorldLayout.MineX = mineCliff.position.x;
            WorldLayout.MineFront = mineCliff.position.z - mineCliff.lossyScale.z / 2 - 0.4f;
            WorldLayout.MineBack = mineCliff.position.z + mineCliff.lossyScale.z / 2 + 0.4f;
            WorldLayout.MineHalfWidth = mineCliff.lossyScale.x / 2 + 0.4f;
            WorldLayout.MineDoorZ = WorldLayout.MineFront - 1.4f;
            foreach (var house in houses)
            {
                BuildingDefinition original = WorldLayout.FindBuilding(house.Id);
                var t = house.Root;
                var definition = new BuildingDefinition(original.Id, original.Name, t.position.x,
                    t.position.z, original.WoodCost, original.CanRepair);
                definition.SetFootprint(t.right.x, t.right.z, t.forward.x, t.forward.z,
                    BuildingDefinition.Width * t.lossyScale.x, BuildingDefinition.Depth * t.lossyScale.z);
                int slot = Array.IndexOf(WorldLayout.Buildings, original);
                WorldLayout.Buildings[slot] = definition;
                house.Definition = definition;
                house.DamagedWall = house.Wall.sharedMaterial;
            }
            for (int i = 0; i < bundles.Count && i < WorldLayout.Resources.Length; i++)
            {
                Vector3 position = bundles[i].transform.position;
                WorldLayout.Resources[i] = new ResourcePoint(position.x, position.z);
            }
            WorldLayout.SpawnX = player.position.x; WorldLayout.SpawnZ = player.position.z;
            ExpandValleyBounds();

        }

#if UNITY_EDITOR
        public void BakeForScene(Action<Material> persistMaterial)
        {
            if (Application.isPlaying || editable)
            {
                throw new InvalidOperationException("Convert the scene once in Edit mode.");
            }
            WorldLayout.ResetLayout();
            BuildWorld();
            foreach (var material in materials) persistMaterial(material);
            materials.Clear();
            player.position = new Vector3(0, 1, -4);
            SnapCamera();
            foreach (var house in houses) house.Restored.SetActive(false);
            fixedBridge.SetActive(false);
            editable = true;
        }
#endif

        private static bool IsOriginalRoad(string objectName)
        {
            switch (objectName)
            {
                case "Main street":
                case "South lane":
                case "Southern houses lane":
                case "Trail to bridge":
                case "Trail to mine": return true;
                default: return objectName.StartsWith("Valley trail");
            }
        }

        private void FindRoads()
        {
            var renderers = GetComponentsInChildren<MeshRenderer>(true);
            var trailMaterials = new HashSet<Material>();
            if (roadMaterial != null)
            {
                trailMaterials.Add(roadMaterial);
            }
            foreach (var item in renderers)
                if (IsOriginalRoad(item.name) && item.sharedMaterial != null)
                {
                    trailMaterials.Add(item.sharedMaterial);
                }
            roads.Clear();
            foreach (var item in renderers)
                if (IsOriginalRoad(item.name) || trailMaterials.Contains(item.sharedMaterial))
                {
                    roads.Add(item);
                }
            foreach (var item in extraRoads)
                if (item != null && !roads.Contains(item))
                {
                    roads.Add(item);
                }
        }

        private bool IsOnRoad(Vector3 position)
        {
            foreach (var road in roads)
            {
                if (road == null || !road.enabled || !road.gameObject.activeInHierarchy)
                {
                    continue;
                }
                var local = road.transform.InverseTransformPoint(position);
                var bounds = road.localBounds;
                if (local.x >= bounds.min.x && local.x <= bounds.max.x && local.z >= bounds.min.z && local.z <= bounds.max.z)
                {
                    return true;
                }
            }
            return false;
        }

        private void RefreshWorld()
        {
            bool sessionChanged = observedSession != saves.State;
            if (sessionChanged)
            {
                if (conversation.Indoors || ElectionPlaying)
                {
                    sceneCamera.orthographicSize = gameplayCameraSize;
                }
                if (chopMotion != null)
                {
                    StopCoroutine(chopMotion);
                }
                ResetFelling();
                electionTableau.SetActive(false);
                conversation.Reset();
            }
            bool teleport = !conversation.Indoors && Vector3.Distance(player.position, StatePosition()) > 3f;
            if (!conversation.Indoors && !ElectionPlaying)
            {
                player.position = StatePosition();
            }
            RefreshWoodland(sessionChanged);
            foreach (HouseView house in houses)
            {
                bool repaired = saves.State.repairedBuildingIds.Contains(house.Definition.Id);
                house.Wall.sharedMaterial = repaired ? house.RestoredWall : house.DamagedWall;
                house.Broken.SetActive(!repaired);
                house.Restored.SetActive(repaired);
            }
            brokenBridge.SetActive(!saves.State.bridgeRepaired);
            fixedBridge.SetActive(saves.State.bridgeRepaired);
            RefreshValleyExpansion();
            RefreshTownspeople();
            if (teleport)
            {
                SnapCamera();
            }
        }

        private void BuildWorld()
        {
            timber = Colored(new Color(0.43f, 0.27f, 0.16f));
            slate = Colored(new Color(0.24f, 0.31f, 0.34f));
            gold = Colored(new Color(0.96f, 0.71f, 0.28f));
            cream = Colored(new Color(0.94f, 0.88f, 0.71f));
            foliage = Colored(new Color(0.21f, 0.35f, 0.29f));
            stone = Colored(new Color(0.38f, 0.41f, 0.39f));
            damagedWall = Colored(new Color(0.43f, 0.45f, 0.40f));
            Material grass = Colored(new Color(0.34f, 0.43f, 0.35f));
            Material trail = Colored(new Color(0.61f, 0.53f, 0.39f));
            roadMaterial = trail;
            Material water = Colored(new Color(0.20f, 0.42f, 0.49f));
            Material ripples = Colored(new Color(0.34f, 0.56f, 0.58f));
            ground = Shape("Town and mine grounds", PrimitiveType.Cube, new Vector3(0, -0.2f, 9.5f), new Vector3(48, 0.3f, 57), grass).transform;
            Shape("Main street", PrimitiveType.Cube, new Vector3(0, -0.03f, -1), new Vector3(44, 0.06f, 2), trail);
            Shape("South lane", PrimitiveType.Cube, new Vector3(0, -0.02f, -8.5f), new Vector3(2, 0.07f, 16), trail);
            Shape("Southern houses lane", PrimitiveType.Cube, new Vector3(0, -0.02f, -12.5f), new Vector3(28, 0.07f, 1.7f), trail);
            Shape("Trail to bridge", PrimitiveType.Cube, new Vector3(14, -0.02f, 8), new Vector3(2.4f, 0.07f, 20), trail);
            Shape("Trail to mine", PrimitiveType.Cube, new Vector3(14, -0.02f, 26), new Vector3(2.4f, 0.07f, 6), trail);
            var crossing = Group("River Crossing").transform;
            crossing.position = new Vector3(0, 0, 20.5f);
            river = Shape("River", PrimitiveType.Cube, new Vector3(0, 0.015f, 20.5f), new Vector3(48, 0.04f, 5), water).transform;
            river.SetParent(crossing, true);
            for (int i = 0; i < 16; i++)
                Shape("Water ripple", PrimitiveType.Cube, new Vector3(-22f + i * 2.9f, 0.045f, 19.2f + (i % 3) * 1.1f), new Vector3(1.2f, 0.012f, 0.08f), ripples).transform.SetParent(crossing, true);
            for (int i = 0; i < WorldLayout.Buildings.Length; i++) BuildHouse(WorldLayout.Buildings[i], i);
            bridge = Group("Bridge").transform;
            bridge.position = new Vector3(WorldLayout.BridgeX, 0, 20.5f);
            bridge.SetParent(crossing, true);
            BuildBridge();
            brokenBridge.transform.SetParent(bridge, true);
            fixedBridge.transform.SetParent(bridge, true);
            Transform mine = Group("Old Mine").transform;
            mine.position = new Vector3(WorldLayout.MineX, 0, 33);
            int firstMinePart = transform.childCount;
            BuildMine();
            while (transform.childCount > firstMinePart)
                transform.GetChild(firstMinePart).SetParent(mine, true);
            Transform woodGroup = Group("Fallen Branches").transform;
            BuildResources();
            foreach (var bundle in bundles) bundle.transform.SetParent(woodGroup, true);
            Transform trees = Group("Boundary Trees").transform;
            int firstTreePart = transform.childCount;
            for (int z = -17; z < 38; z += 4)
            {
                if (z >= 17 && z <= 24)
                {
                    continue;
                }
                BuildTree(-24f, z); BuildTree(24f, z + 1);
            }
            for (int x = -21; x <= 21; x += 4) { BuildTree(x, -19f); BuildTree(x, 38f); }

            while (transform.childCount > firstTreePart)
                transform.GetChild(firstTreePart).SetParent(trees, true);

            GameObject miner = Group("Player");
            player = miner.transform;
            Shape("Miner body", PrimitiveType.Capsule, Vector3.zero, new Vector3(0.65f, 0.65f, 0.65f),
                Colored(new Color(0.27f, 0.48f, 0.57f)), player);
            Shape("Hard hat", PrimitiveType.Sphere, new Vector3(0, 0.58f, 0), new Vector3(0.76f, 0.3f, 0.76f), gold, player);
            Shape("Hat lamp", PrimitiveType.Sphere, new Vector3(0, 0.6f, -0.35f), Vector3.one * 0.18f, cream, player);

            GameObject cameraObject = Group("Mining Town Camera");
            sceneCamera = cameraObject.AddComponent<Camera>();
            sceneCamera.tag = "MainCamera";
            sceneCamera.orthographic = true;
            sceneCamera.orthographicSize = 9f;
            sceneCamera.nearClipPlane = 0.1f; sceneCamera.farClipPlane = 150f;
            sceneCamera.rect = new Rect(0, 0, 1, 1);
            sceneCamera.clearFlags = CameraClearFlags.SolidColor;
            sceneCamera.backgroundColor = new Color(0.14f, 0.22f, 0.21f);
            cameraObject.transform.rotation = Quaternion.LookRotation(-CameraOffset, Vector3.up);
            cameraObject.AddComponent<AudioListener>();
        }

        private void BuildTree(float x, float z)
        {
            if (art != null)
            {
                float v = Mathf.PerlinNoise(x * .19f + 43.7f, z * .16f + 17.2f);
                DrawTree(transform, new Vector3(x,0,z), v > .61f, 3.1f + v * 1.7f);
                return;
            }
            Shape("Tree trunk", PrimitiveType.Cylinder, new Vector3(x, 0.65f, z), new Vector3(0.3f, 0.65f, 0.3f), timber);
            Shape("Tree canopy", PrimitiveType.Sphere, new Vector3(x, 2.1f, z), new Vector3(2, 2.5f, 2), foliage);
            BlockOutdoorScenery(new Vector3(x, 0, z), .34f, .34f);
        }

        private void BuildHouse(BuildingDefinition definition, int index)
        {
            GameObject root = Group(definition.Name);
            root.transform.localPosition = new Vector3(definition.X, 0, definition.Z);
            GameObject damaged = Group("Unrepaired details", root.transform);
            GameObject restored = Group("Restored details", root.transform);
            float height = definition.CanRepair ? 2.4f : 1.2f;
            Renderer wall = Shape("Walls", PrimitiveType.Cube, new Vector3(0, height / 2f, 0),
                new Vector3(BuildingDefinition.Width, height, BuildingDefinition.Depth), damagedWall, root.transform).GetComponent<Renderer>();
            Material warmWall = Colored(new Color(0.72f + index * 0.025f, 0.59f + index * 0.018f, 0.42f));
            houses.Add(new HouseView { Definition = definition, Id = definition.Id, Root = root.transform, DamagedWall = damagedWall, Wall = wall, RestoredWall = warmWall,
                Broken = damaged, Restored = restored });
            Shape("Porch", PrimitiveType.Cube, new Vector3(0, 0.08f, -1.85f), new Vector3(2.7f, 0.15f, 0.9f), timber, root.transform);
            if (!definition.CanRepair)
            {
                GameObject fallenRoof = Shape("Collapsed roof", PrimitiveType.Cube, new Vector3(-0.4f, 1.35f, 0.2f), new Vector3(2, 0.2f, 2.5f), slate, damaged.transform);
                fallenRoof.transform.localRotation = Quaternion.Euler(10, 12, 24);
                Shape("Broken chimney", PrimitiveType.Cube, new Vector3(0.9f, 1.5f, 0.7f), new Vector3(0.5f, 1.6f, 0.5f), stone, damaged.transform);
                for (int i = 0; i < 4; i++)
                    Shape("Rubble", PrimitiveType.Cube, new Vector3(-1f + i * 0.65f, 0.35f, -1.2f), new Vector3(0.45f, 0.7f, 0.5f), stone, damaged.transform);
                return;
            }
            Shape("Door", PrimitiveType.Cube, new Vector3(0, 0.8f, -1.39f), new Vector3(0.65f, 1.6f, 0.1f), timber, root.transform);
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject roof = Shape("Roof slope", PrimitiveType.Cube, new Vector3(side * 0.8f, 2.7f, 0), new Vector3(2, 0.2f, 3.1f), slate, root.transform);
                roof.transform.localRotation = Quaternion.Euler(0, 0, -side * 26);
                Shape("Window", PrimitiveType.Cube, new Vector3(side * 0.95f, 1.4f, -1.4f), new Vector3(0.55f, 0.7f, 0.12f), gold, restored.transform);
                for (int board = 0; board < 2; board++)
                {
                    GameObject plank = Shape("Boarded window", PrimitiveType.Cube, new Vector3(side * 0.95f, 1.15f + board * 0.4f, -1.44f), new Vector3(0.85f, 0.18f, 0.16f), timber, damaged.transform);
                    plank.transform.localRotation = Quaternion.Euler(0, 0, side * 12);
                }
            }
            Shape("Chimney", PrimitiveType.Cube, new Vector3(0.8f, 3.1f, 0.5f), new Vector3(0.45f, 1, 0.5f), stone, root.transform);
            Shape("Front trim", PrimitiveType.Cube, new Vector3(0, 2.2f, -1.42f), new Vector3(3, 0.14f, 0.12f), cream, restored.transform);
            if (definition.Id == "workshop")
            {
                BuildWorkshopFront(root.transform, damaged.transform, restored.transform);
            }
        }

        private void BuildResources()
        {
            for (int i = bundles.Count; i < WorldLayout.Resources.Length; i++)
            {
                ResourcePoint point = WorldLayout.Resources[i];
                GameObject bundle = Group("Fallen branches " + i);
                bundle.transform.localPosition = new Vector3(point.X, 0, point.Z);
                bundles.Add(bundle);
                if (!Application.isPlaying)
                {
                    MakeStick(bundle.transform, new Vector3(0,.13f,0), 63, 1.28f);
                    MakeStick(bundle.transform, new Vector3(.12f,.16f,.14f), -52, 1.04f);
                }
            }
        }

        private void BuildBridge()
        {
            brokenBridge = Group("Broken bridge");
            fixedBridge = Group("Restored bridge");
            Material lighterBridgePlank = Colored(new Color(0.56f, 0.38f, 0.23f));
            for (int i = 0; i <= 12; i++)
            {
                float z = 17.8f + i * 0.45f;
                Shape("Bridge plank", PrimitiveType.Cube, new Vector3(WorldLayout.BridgeX, 0.12f, z),
                    new Vector3(3.8f, 0.18f, 0.43f), i % 3 == 0 ? lighterBridgePlank : timber, fixedBridge.transform);
                if (i < 2 || i > 10)
                {
                    GameObject piece = Shape("Broken deck", PrimitiveType.Cube, new Vector3(WorldLayout.BridgeX, 0.1f, z), new Vector3(3.4f, 0.15f, 0.35f), timber, brokenBridge.transform);
                    piece.transform.localRotation = Quaternion.Euler(0, (i % 2 == 0 ? 8 : -8), 0);
                }
            }
            for (int side = -1; side <= 1; side += 2)
            {
                float x = WorldLayout.BridgeX + side * 1.85f;
                for (int i = 0; i < 4; i++)
                    Shape("Bridge post", PrimitiveType.Cube, new Vector3(x, 0.65f, 18f + i * 1.7f), new Vector3(0.18f, 1.3f, 0.18f), timber, fixedBridge.transform);
                Shape("Bridge rail", PrimitiveType.Cube, new Vector3(x, 1.15f, 20.5f), new Vector3(0.15f, 0.15f, 5.4f), cream, fixedBridge.transform);
            }
            Shape("Repair barricade", PrimitiveType.Cube, new Vector3(WorldLayout.BridgeX, 0.8f, 17.85f), new Vector3(3.3f, 0.25f, 0.15f), gold, brokenBridge.transform);
        }

        private void BuildMine()
        {
            Material darkness = Colored(new Color(0.045f, 0.065f, 0.065f));
            mineCliff = Shape("Rock cliff", PrimitiveType.Cube, new Vector3(WorldLayout.MineX, 2.1f, 33), new Vector3(6.6f, 4.2f, 6.4f), stone).transform;
            Shape("Mine landing entrance", PrimitiveType.Cube, new Vector3(WorldLayout.MineX, 1.35f, 29.7f), new Vector3(2.7f, 2.7f, 0.15f), darkness);
            for (int side = -1; side <= 1; side += 2)
                Shape("Mine timber support", PrimitiveType.Cube, new Vector3(WorldLayout.MineX + side * 1.55f, 1.5f, 29.6f), new Vector3(0.3f, 3, 0.35f), timber);
            Shape("Mine lintel", PrimitiveType.Cube, new Vector3(WorldLayout.MineX, 2.9f, 29.6f), new Vector3(3.4f, 0.35f, 0.35f), timber);
        }

        private GameObject Group(string objectName, Transform parent = null)
        {
            var result = new GameObject(objectName);
            result.transform.SetParent(parent == null ? transform : parent, false);
            return result;
        }

        private Material Colored(Color color)
        {
            Material material;
            if (worldMaterial != null)
            {
                material = new Material(worldMaterial);
            }
            else
            {
                string shaderName = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null ? "Unlit/Color" : "Universal Render Pipeline/Unlit";
                Shader shader = Shader.Find(shaderName);
                if (shader == null)
                {
                    throw new InvalidOperationException("Create the demo with the Mining Town menu to assign its material.");
                }

                material = new Material(shader);
            }
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }
            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }
            materials.Add(material);
            return material;
        }

        private GameObject Shape(string objectName, PrimitiveType type, Vector3 position, Vector3 scale, Material material, Transform parent = null)
        {
            GameObject item = GameObject.CreatePrimitive(type);
            item.name = objectName;
            item.transform.SetParent(parent == null ? transform : parent, false);
            item.transform.localPosition = position;
            item.transform.localScale = scale;
            item.GetComponent<Renderer>().sharedMaterial = material;
            Collider collider = item.GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = false;
                if (Application.isPlaying)
                {
                    Destroy(collider);
                }
                else
                {
                    DestroyImmediate(collider);
                }
            }
            return item;
        }
    }
}
