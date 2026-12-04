using System;
using System.Collections.Generic;
using UnityEngine;

namespace MiningTown
{
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(SaveManager))]
    [DisallowMultipleComponent]
    public sealed partial class MiningTownPrototype : MonoBehaviour
    {
        public Material worldMaterial;
        [SerializeField, Range(1f, 2f)] private float roadSpeedMultiplier = 1.2f;
        [Tooltip("Extra flat road cubes, for paths using a different material.")]
        [SerializeField] private List<MeshRenderer> extraRoads = new List<MeshRenderer>();
        [SerializeField, HideInInspector] private Material roadMaterial;
        private readonly List<MeshRenderer> roads = new List<MeshRenderer>();
        private SaveManager saves;
        [SerializeField, HideInInspector] private bool editable;
        [SerializeField, HideInInspector] private Transform player;
        [SerializeField, HideInInspector] private Transform ground, river, bridge, mineCliff;
        public bool IsEditableScene { get { return editable; } }
        [SerializeField, HideInInspector] private Camera sceneCamera;
        private readonly List<Material> materials = new List<Material>();
        [SerializeField, HideInInspector] private List<GameObject> bundles = new List<GameObject>();
        [SerializeField, HideInInspector] private List<HouseView> houses = new List<HouseView>();
        [SerializeField, HideInInspector] private GameObject brokenBridge, fixedBridge;
        private Material timber, slate, gold, cream, foliage, stone, damagedWall;
        private GUIStyle titleStyle, headingStyle, textStyle, smallStyle, buttonStyle, primaryButtonStyle, tagStyle;
        private bool mapOpen;
        private Vector2 pointer;
        private bool pointerReleased;
        private Action pendingAction;
        private string pendingTitle;
        private static readonly Vector3 CameraOffset = new Vector3(0, 18f, -15f);
        private const float OpeningShotDuration = 8f;
        private float openingStartedAt;
        private float gameplayCameraSize;
        private int openingShot;
        private bool openingActive;
        private GUIStyle openingCaptionStyle;
        private AudioSource introMusic, forestAmbience, restoredTownMusic;
        private AudioSource gameplayEffects;
        private AudioClip houseRepairCue, bridgeRepairCue;

        private static readonly string[] OpeningTitles =
        {
            "The mountain trail", "A town in the valley", "The first crossing"
        };

        private static readonly string[] OpeningCaptions =
        {
            "You set out through the mountains. By dusk, the trail is gone and you can no longer find your way back.",
            "Below the trees, you find an old mining town. The mine has closed, but a few families still call this valley home.",
            "The bridge is broken. If you can gather enough wood to mend it, the town will have its crossing back."
        };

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
        }

        private struct Target
        {
            public string Kind, Id;
            public int NodeId;
            public string Prompt;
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
            for (int i = 0; i < bundles.Count; i++)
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

        private void Start()
        {
            saves = GetComponent<SaveManager>();
            if (!editable)
            {
                BuildWorld();
            }
            BuildValleyExpansion();
            FindRoads();
            ApplyCainosArt();
            saves.StateChanged += RefreshWorld;
            RefreshWorld();
            SnapCamera();
            ApplyExplorerArt();
            PlaceArcadeMiner();
            PlaceBridgeKeeper();
            PlaceMaraOutside();
            PlaceLena();
            PlaceRowan();
            BuildExpansionResidents();
            RefreshValleyExpansion();
            gameplayCameraSize = sceneCamera.orthographicSize;
            FrameTitle();
            ReadAudioSettings();
            introMusic = CreateSoundtrackSource("Windswept", false);
            forestAmbience = CreateSoundtrackSource("ForestAmbience", true);
            restoredTownMusic = CreateSoundtrackSource("ASmallFireWillDo", true);
            mineMusic = CreateSoundtrackSource("DeepHumidity", true);
            gameplayEffects = gameObject.AddComponent<AudioSource>();
            gameplayEffects.playOnAwake = false;
            houseRepairCue = Resources.Load<AudioClip>("MiningTownAudio/HouseRepair");
            bridgeRepairCue = Resources.Load<AudioClip>("MiningTownAudio/BridgeRepair");
        }

        private void FrameTitle()
        {
            // Leave the right side open to show the main street behind the title menu.
            Vector3 focus = new Vector3(WorldLayout.SpawnX - 7f, 0, WorldLayout.SpawnZ + 4f);
            sceneCamera.transform.position = focus + CameraOffset;
            sceneCamera.orthographicSize = gameplayCameraSize * 1.25f;
        }

        private void PlayOpeningMusic()
        {
            if (openingActive && introMusic != null)
            {
                introMusic.volume = 0f;
                if (musicEnabled)
                {
                    introMusic.volume = 0.32f;
                    introMusic.Play();
                }
            }
        }

        private void Update()
        {
            UpdateSoundtrack();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            Vector2 screenPoint;
            pointerReleased = PrototypeInput.PointerReleased(out screenPoint);
            pointer = ScreenToUi(screenPoint);
#endif
            if (player == null)
            {
                return;
            }
            if (interfaceScreen == InterfaceScreen.Title)
            {
                if (PrototypeInput.SkipCutscenePressed())
                {
                    pendingAction = null;
                }
                return;
            }
            if (interfaceScreen == InterfaceScreen.Paused)
            {
                if (PrototypeInput.MenuPressed() || PrototypeInput.SkipCutscenePressed())
                {
                    if (pendingAction != null)
                    {
                        pendingAction = null;
                    }
                    else if (showSettings || showSaveTools)
                    {
                        showSettings = showSaveTools = false;
                    }
                    else
                    {
                        ResumeGame();
                    }
                }
                return;
            }
            if (openingActive)
            {
                if (PrototypeInput.SkipCutscenePressed())
                {
                    FinishOpening();
                }
                else if (PrototypeInput.InteractPressed() || Time.unscaledTime - openingStartedAt >= OpeningShotDuration)
                {
                    AdvanceOpening();
                }
                return;
            }
            bool escapeToPause = !mapOpen && npcInteractionState == NpcInteractionState.Idle
                && PrototypeInput.SkipCutscenePressed();
            if (PrototypeInput.MenuPressed() || escapeToPause)
            {
                OpenPauseMenu();
                return;
            }
            if (IsInMaraShop)
            {
                UpdateMaraShop();
                return;
            }
            if (npcInteractionState != NpcInteractionState.Idle)
            {
                if (ArcadeIsOpen && MinecartSpinning)
                {
                    saves.RecordActivePlay(Time.unscaledDeltaTime);
                    UpdateWheelSpin();
                }
                if (PrototypeInput.SkipCutscenePressed())
                {
                    if (ArcadeIsOpen)
                    {
                        ReturnToArcadeMiner();
                    }
                    else
                    {
                        npcInteractionState = NpcInteractionState.Idle;
                    }
                }
                return;
            }
            if (PrototypeInput.MapPressed())
            {
                mapOpen = !mapOpen;
                return;
            }
            if (mapOpen)
            {
                if (PrototypeInput.SkipCutscenePressed())
                {
                    mapOpen = false;
                }
                return;
            }
            Vector2 input = PrototypeInput.Movement();
            if (input.sqrMagnitude > 0f)
            {
                Vector3 previous = StatePosition();
                float multiplier = IsOnRoad(player.position) ? roadSpeedMultiplier : 1f;
                float distance = 5f * multiplier * Mathf.Min(Time.deltaTime, 0.05f);
                // Each move goes through the normal wall, river and bridge checks.
                int steps = Mathf.Max(1, Mathf.CeilToInt(distance / 0.3f));
                float step = distance / steps;
                for (int i = 0; i < steps; i++)
                    saves.MovePlayer(input.x * step, input.y * step);
                if (StatePosition() != previous)
                {
                    saves.RecordActivePlay(Time.unscaledDeltaTime);
                }
            }
            player.position = StatePosition();
            if (PrototypeInput.InteractPressed())
            {
                Interact();
            }
        }

        private AudioSource CreateSoundtrackSource(string clipName, bool loop)
        {
            var clip = Resources.Load<AudioClip>("MiningTownAudio/" + clipName);
            if (clip == null)
            {
                return null;
            }

            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = clip;
            source.loop = loop;
            source.volume = 0f;
            return source;
        }

        private void UpdateSoundtrack()
        {
            if (saves == null)
            {
                return;
            }
            if (openingActive && musicEnabled)
            {
                return;
            }

            float ambienceVolume = 0f;
            float townVolume = 0f;
            float arcadeVolume = 0f;
            if (musicEnabled && interfaceScreen != InterfaceScreen.Title)
            {
                bool townRestored = saves.State.bridgeRepaired || saves.State.repairedBuildingIds.Count > 0;
                if (ArcadeIsOpen)
                {
                    arcadeVolume = 0.36f;
                }
                else if (townRestored)
                {
                    ambienceVolume = 0.12f;
                    townVolume = 0.30f;
                }
                else
                {
                    ambienceVolume = 0.24f;
                }
            }

            FadeSoundtrack(introMusic, 0f);
            FadeSoundtrack(forestAmbience, ambienceVolume);
            FadeSoundtrack(restoredTownMusic, townVolume);
            FadeSoundtrack(mineMusic, arcadeVolume);
        }

        private static void FadeSoundtrack(AudioSource source, float targetVolume)
        {
            if (source == null)
            {
                return;
            }

            if (targetVolume > 0f && !source.isPlaying)
            {
                source.Play();
            }
            source.volume = Mathf.MoveTowards(source.volume, targetVolume, Time.unscaledDeltaTime * 0.22f);
            if (source.volume == 0f && targetVolume == 0f && source.isPlaying)
            {
                source.Stop();
            }
        }

        private void PlayGameplayEffect(AudioClip clip)
        {
            if (clip != null && effectsEnabled)
            {
                gameplayEffects.PlayOneShot(clip, 0.65f);
            }
        }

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

        private void LateUpdate()
        {
            if (sceneCamera == null || player == null || interfaceScreen != InterfaceScreen.Playing)
            {
                return;
            }
            UpdateExplorerArt();
            AnimateResidents();
            if (IsInMaraShop)
            {
                return;
            }
            if (openingActive)
            {
                FrameOpening();
                return;
            }
            Vector3 target = new Vector3(player.position.x, 0, player.position.z) + CameraOffset;
            sceneCamera.transform.position = Vector3.Lerp(sceneCamera.transform.position, target,
                1f - Mathf.Exp(-9f * Time.deltaTime));
        }

        private void AdvanceOpening()
        {
            if (openingShot == OpeningCaptions.Length - 1)
            {
                FinishOpening();
                return;
            }

            openingShot++;
            openingStartedAt = Time.unscaledTime;
        }

        private void FinishOpening()
        {
            openingActive = false;
            sceneCamera.orthographicSize = gameplayCameraSize;
            SnapCamera();
        }

        private void FrameOpening()
        {
            float progress = Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - openingStartedAt) / OpeningShotDuration);
            Vector3 focus;
            switch (openingShot)
            {
                case 0:
                    focus = new Vector3(Mathf.Lerp(-14f, -11f, progress), 0, Mathf.Lerp(-11f, -8f, progress));
                    sceneCamera.orthographicSize = gameplayCameraSize * 0.8f;
                    break;
                case 1:
                    focus = new Vector3(Mathf.Lerp(-6f, 3f, progress), 0, 0);
                    sceneCamera.orthographicSize = gameplayCameraSize * 1.35f;
                    break;
                default:
                    focus = new Vector3(WorldLayout.BridgeX - 2f, 0,
                        Mathf.Lerp(WorldLayout.BridgeApproachZ, WorldLayout.RiverNorth, progress));
                    sceneCamera.orthographicSize = gameplayCameraSize;
                    break;
            }
            sceneCamera.transform.position = focus + CameraOffset;
        }

        private Vector3 StatePosition()
        { return new Vector3(saves.State.playerX, saves.State.playerY, saves.State.playerZ); }

        private void SnapCamera()
        {
            if (sceneCamera != null)
            {
                sceneCamera.transform.position = new Vector3(player.position.x, 0, player.position.z) + CameraOffset;
            }
        }

        private float Distance(float x, float z)
        { return Vector2.Distance(new Vector2(player.position.x, player.position.z), new Vector2(x, z)); }

        private Target NearestTarget()
        {
            Target target = new Target { Kind = "", Prompt = "" };
            float best = 2.1f;
            for (int i = 0; i < WorldLayout.Resources.Length; i++)
            {
                if (saves.State.collectedWoodIds.Contains(i))
                {
                    continue;
                }
                ResourcePoint p = WorldLayout.Resources[i];
                float distance = Distance(p.X, p.Z);
                if (distance < best)
                {
                    best = distance;
                    target = new Target { Kind = "wood", NodeId = i, Prompt = "[E] Collect wood (+2)" };
                }
            }
            foreach (BuildingDefinition house in WorldLayout.Buildings)
            {
                float distance = Distance(house.DoorX, house.DoorZ);
                bool isShop = house.Id == ShopBuildingId && maraOutside != null;
                if (isShop && !MaraShopRepaired)
                {
                    distance = Mathf.Min(distance, Distance(maraOutside.position.x, maraOutside.position.z));
                }
                if (distance >= best)
                {
                    continue;
                }
                best = distance;
                if (isShop)
                {
                    if (MaraShopRepaired)
                    {
                        target = new Target
                        {
                            Kind = "enterShop",
                            Prompt = "[E] Enter Mara's shop"
                        };
                    }
                    else
                    {
                        target = new Target
                        {
                            Kind = "mara",
                            Prompt = "[E] Talk to Mara, the shopkeeper"
                        };
                    }
                    continue;
                }
                if (house.Id == "ruins")
                {
                    target = new Target { Kind = "ruins", Prompt = "[E] Inspect the abandoned ruins" };
                    continue;
                }
                string prompt = house.Name + " is restored.";
                if (!saves.State.repairedBuildingIds.Contains(house.Id))
                {
                    prompt = "[E] Repair " + house.Name + " (" + saves.State.wood + " / " + house.WoodCost + " wood)";
                }
                target = new Target { Kind = "house", Id = house.Id, Prompt = prompt };
            }
            if (saves.State.bridgeRepaired && arcadeMiner != null)
            {
                float distance = Distance(arcadeMiner.position.x, arcadeMiner.position.z);
                if (distance < best)
                {
                    best = distance;
                    target = new Target { Kind = "arcadeMiner", Prompt = "[E] Talk to the retired miner" };
                }
            }
            if (bridgeKeeper != null)
            {
                float distance = Distance(bridgeKeeper.position.x, bridgeKeeper.position.z);
                if (distance < best)
                {
                    best = distance;
                    target = new Target { Kind = "bridgeKeeper", Prompt = "[E] Talk to Cal, the bridge keeper" };
                }
            }
            if (lena != null)
            {
                float distance = Distance(lena.position.x, lena.position.z);
                if (distance < best)
                {
                    best = distance;
                    target = new Target { Kind = "lena", Prompt = "[E] Talk to Lena, the caretaker" };
                }
            }
            if (rowan != null)
            {
                PickValleyTarget(ref target, ref best, rowan.position.x, rowan.position.z, "rowan", "", "[E] Talk to Rowan, the surveyor");
            }
            ConsiderValleyTargets(ref target, ref best);
            ConsiderExpansionResidents(ref target, ref best);
            if (String.IsNullOrEmpty(target.Kind) && !saves.State.bridgeRepaired && Distance(WorldLayout.BridgeX, WorldLayout.BridgeApproachZ) < best)
            {
                target.Prompt = "Talk to Cal beside the trail to repair the bridge.";
            }
            return target;
        }

        private void Interact()
        {
            if (interfaceScreen != InterfaceScreen.Playing || mapOpen || pendingAction != null || npcInteractionState != NpcInteractionState.Idle)
            {
                return;
            }
            Target target = NearestTarget();
            switch (target.Kind)
            {
                case "wood": saves.Collect(target.NodeId); break;
                case "house": RepairHouseWithCue(target.Id); break;
                case "ruins": saves.InspectRuins(); break;
                case "mara": npcInteractionState = NpcInteractionState.TalkingToMaraOutside; break;
                case "enterShop": EnterMaraShop(); break;
                case "bridgeKeeper": TalkToBridgeKeeper(); break;
                case "arcadeMiner": TalkToArcadeMiner(); break;
                case "lena": TalkToLena(); break;
                case "rowan": npcInteractionState = NpcInteractionState.TalkingToRowan; break;
                case "trail": saves.ClearForestTrail(); break;
                case "supply": saves.RecoverSupply(target.Id); break;
                case "landmark": saves.InspectLandmark(target.Id); break;
                case "trailNote": saves.ShowMessage("Follow the western road to the fallen timber. The tool chest is beyond it."); break;
                case "nora": TalkToExpansionResident(true); break;
                case "inez": TalkToExpansionResident(false); break;
            }
        }

        private void RepairHouseWithCue(string buildingId)
        {
            int repairedCount = saves.State.repairedBuildingIds.Count;
            saves.RepairBuilding(buildingId);
            if (saves.State.repairedBuildingIds.Count > repairedCount)
            {
                PlayGameplayEffect(houseRepairCue);
            }
        }

        private void RefreshWorld()
        {
            bool teleport = false;
            if (!IsInMaraShop)
            {
                teleport = Vector3.Distance(player.position, StatePosition()) > 3f;
                player.position = StatePosition();
            }
            for (int i = 0; i < bundles.Count; i++)
                bundles[i].SetActive(!saves.State.collectedWoodIds.Contains(i));
            foreach (HouseView house in houses)
            {
                bool repaired = saves.State.repairedBuildingIds.Contains(house.Definition.Id);
                house.Wall.sharedMaterial = repaired ? house.RestoredWall : house.DamagedWall;
                house.Broken.SetActive(!repaired);
                house.Restored.SetActive(repaired);
            }
            brokenBridge.SetActive(!saves.State.bridgeRepaired);
            fixedBridge.SetActive(saves.State.bridgeRepaired);
            UpdateMaraOutside();
            RefreshValleyExpansion();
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
            Transform mine = Group("Sealed Mine").transform;
            mine.position = new Vector3(WorldLayout.MineX, 0, 33);
            int firstMinePart = transform.childCount;
            BuildMine();
            while (transform.childCount > firstMinePart)
                transform.GetChild(firstMinePart).SetParent(mine, true);
            Transform woodGroup = Group("Wood Bundles").transform;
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
            Shape("Tree trunk", PrimitiveType.Cylinder, new Vector3(x, 0.65f, z), new Vector3(0.3f, 0.65f, 0.3f), timber);
            Shape("Tree canopy", PrimitiveType.Sphere, new Vector3(x, 2.1f, z), new Vector3(2, 2.5f, 2), foliage);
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
                if (definition.Id == "ruins")
                {
                    Shape("Brass survey marker", PrimitiveType.Cube, new Vector3(0.56f, 0.95f, -1.38f), new Vector3(0.34f, 0.25f, 0.06f), gold, root.transform);
                }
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
                GameObject bundle = Group("Wood bundle " + i);
                bundle.transform.localPosition = new Vector3(point.X, 0, point.Z);
                bundles.Add(bundle);
                for (int log = 0; log < 3; log++)
                {
                    GameObject logObject = Shape("Log", PrimitiveType.Cylinder, new Vector3(0, 0.22f, (log - 1) * 0.3f), new Vector3(0.28f, 0.65f, 0.28f), timber, bundle.transform);
                    logObject.transform.localRotation = Quaternion.Euler(0, 0, 90);
                }
                Shape("Bundle marker", PrimitiveType.Cylinder, new Vector3(0, 0.02f, 0), new Vector3(1.75f, 0.025f, 1.25f), gold, bundle.transform);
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
            Shape("Sealed mine opening", PrimitiveType.Cube, new Vector3(WorldLayout.MineX, 1.35f, 29.7f), new Vector3(2.7f, 2.7f, 0.15f), darkness);
            for (int side = -1; side <= 1; side += 2)
                Shape("Mine timber support", PrimitiveType.Cube, new Vector3(WorldLayout.MineX + side * 1.55f, 1.5f, 29.6f), new Vector3(0.3f, 3, 0.35f), timber);
            Shape("Mine lintel", PrimitiveType.Cube, new Vector3(WorldLayout.MineX, 2.9f, 29.6f), new Vector3(3.4f, 0.35f, 0.35f), timber);
            for (int i = 0; i < 3; i++)
            {
                GameObject board = Shape("Sealed entrance board", PrimitiveType.Cube, new Vector3(WorldLayout.MineX, 0.55f + i * 0.7f, 29.5f), new Vector3(3, 0.25f, 0.25f), timber);
                board.transform.localRotation = Quaternion.Euler(0, 0, (i % 2 == 0 ? 8 : -8));
            }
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
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null)
                {
                    shader = Shader.Find("Unlit/Color");
                }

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

        private void Styles()
        {
            if (titleStyle != null)
            {
                return;
            }
            interfaceFont = Resources.Load<Font>("MiningTownUI/PixelifySans");
            mastheadStyle = DisplayStyle(56);
            titleStyle = DisplayStyle(32);
            headingStyle = LabelStyle(20, true);
            textStyle = LabelStyle(18, false);
            counterStyle = LabelStyle(18, true);
            counterStyle.alignment = TextAnchor.MiddleLeft;
            rightCounterStyle = LabelStyle(20, true);
            rightCounterStyle.alignment = TextAnchor.MiddleRight;
            smallStyle = LabelStyle(16, false);
            smallStyle.normal.textColor = Ash;
            dimStyle = LabelStyle(16, false);
            dimStyle.normal.textColor = Ash;
            restoredStyle = LabelStyle(16, true);
            restoredStyle.normal.textColor = RestoredGreen;
            openingCaptionStyle = LabelStyle(20, false);
            tagStyle = LabelStyle(16, true);
            tagStyle.alignment = TextAnchor.MiddleCenter;
            buttonStyle = new GUIStyle
            {
                font = interfaceFont, fontSize = 18, wordWrap = true, alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(8, 8, 2, 2)
            };
            primaryButtonStyle = new GUIStyle(buttonStyle) { fontStyle = FontStyle.Bold };
        }

        private GUIStyle LabelStyle(int size, bool bold)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                font = interfaceFont, fontSize = size, wordWrap = true
            };
            if (bold)
            {
                style.fontStyle = FontStyle.Bold;
            }
            style.normal.textColor = Parchment;
            return style;
        }

        private static void Panel(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        private Vector2 GuiPointer()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            return pointer;
#else
            return Event.current.mousePosition;
#endif
        }

        private bool Button(Rect rect, string caption, GUIStyle style = null)
        {
            if (style == null)
            {
                style = buttonStyle;
            }
            bool hovered = GUI.enabled && rect.Contains(GuiPointer());
            Color face = Charcoal;
            Color border = TimberBrown;
            Color ink = Parchment;
            if (style == primaryButtonStyle)
            {
                face = Amber;
                border = DustTan;
                ink = PanelInk;
            }
            if (hovered)
            {
                face = DustTan;
                border = Amber;
                ink = PanelInk;
            }
            if (!GUI.enabled)
            {
                face = PanelInk;
                border = Charcoal;
                ink = Ash;
            }
            Panel(rect, border);
            Panel(new Rect(rect.x + 2, rect.y + 2, rect.width - 4, rect.height - 4), face);
            style.normal.textColor = ink;
            style.hover.textColor = ink;
            style.active.textColor = ink;
            style.focused.textColor = ink;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            GUI.Box(rect, caption, style);
            if (hovered && pointerReleased && Event.current.type == EventType.Repaint)
            {
                pointerReleased = false;
                return true;
            }
            return false;
#else
            return GUI.Button(rect, caption, style);
#endif
        }

        private void OnGUI()
        {
            if (saves == null || player == null)
            {
                return;
            }
            Matrix4x4 oldMatrix = GUI.matrix;
            Vector2 offset = UiOffset;
            float scale = UiScale;
            GUI.matrix = Matrix4x4.TRS(new Vector3(offset.x, offset.y, 0), Quaternion.identity,
                new Vector3(scale, scale, 1));
            Styles();
            GUI.enabled = pendingAction == null;
            if (interfaceScreen == InterfaceScreen.Title)
            {
                DrawTitleMenu();
            }
            else if (interfaceScreen == InterfaceScreen.Paused)
            {
                DrawPauseMenu();
            }
            else if (openingActive)
            {
                DrawOpening();
            }
            else
            {
                DrawGameplayInterface();
            }
            GUI.enabled = true;
            if (pendingAction != null)
            {
                DrawConfirmation();
            }
            GUI.matrix = oldMatrix;
        }

        private void DrawGameplayInterface()
        {
            if (ArcadeIsOpen)
            {
                DrawMinecart();
            }
            else if (IsInMaraShop)
            {
                DrawMaraShop();
            }
            else if (mapOpen)
            {
                DrawExpandedMap();
            }
            else
            {
                DrawWorldLabels();
                switch (npcInteractionState)
                {
                    case NpcInteractionState.TalkingToMiner:
                        DrawArcadeDialogue();
                        break;
                    case NpcInteractionState.TalkingToBridgeKeeper:
                        DrawBridgeKeeperDialogue();
                        break;
                    case NpcInteractionState.TalkingToMaraOutside:
                        DrawMaraOutsideDialogue();
                        break;
                    case NpcInteractionState.TalkingToLena:
                        DrawLenaDialogue();
                        break;
                    case NpcInteractionState.TalkingToRowan:
                        DrawRowanDialogue();
                        break;
                    case NpcInteractionState.TalkingToNora:
                        DrawExpansionResident(true);
                        break;
                    case NpcInteractionState.TalkingToInez:
                        DrawExpansionResident(false);
                        break;
                    default:
                        DrawHud();
                        return;
                }
            }
            if (Button(new Rect(1080, 8, 176, 35), "Pause [M]"))
            {
                OpenPauseMenu();
            }
        }

        private void DrawOpening()
        {
            FramedPanel(new Rect(24, 20, 245, 50), PanelInk);
            GUI.Label(new Rect(40, 25, 211, 40), "Mining Town", titleStyle);
            FramedPanel(new Rect(24, 539, 1232, 157), PanelInk);
            GUI.Label(new Rect(47, 554, 820, 43), OpeningTitles[openingShot], titleStyle);
            GUI.Label(new Rect(47, 607, 852, 70), OpeningCaptions[openingShot], openingCaptionStyle);
            string next = "Continue [E]";
            if (openingShot == OpeningCaptions.Length - 1)
            {
                next = "Enter town [E]";
            }
            bool advance = Button(new Rect(912, 622, 150, 47), next, primaryButtonStyle);
            bool skip = Button(new Rect(1074, 622, 150, 47), "Skip intro [Esc]");
            if (skip)
            {
                FinishOpening();
            }
            else if (advance)
            {
                AdvanceOpening();
            }
        }

        private void DrawHud()
        {
            UpdateHudValues();
            DrawHudCounter(23, "Wood", displayedWood, woodChangedAt, true);
            DrawHudCounter(72, "Honor", displayedHonor, honorChangedAt, false);

            string bridgeStatus = "Bridge closed";
            if (saves.State.bridgeRepaired)
            {
                bridgeStatus = "Bridge open";
            }
            FramedPanel(new Rect(24, 122, 260, 35), PanelInk);
            GUI.Label(new Rect(34, 127, 244, 25), bridgeStatus + "   ·   Repairs "
                + saves.State.repairedBuildingIds.Count + "/" + GameRules.RepairableHouseCount, smallStyle);

            if (Button(new Rect(845, 23, 157, 42), "Pause [M]"))
            {
                OpenPauseMenu();
            }
            DrawTownMap(new Rect(1022, 23, 234, 242));

            FramedPanel(new Rect(24, 582, 1232, 114), PanelInk);
            GUI.Label(new Rect(42, 593, 1190, 28), DemoObjective(), headingStyle);
            Target target = NearestTarget();
            GUI.Label(new Rect(42, 627, 1016, 29), target.Prompt, textStyle);
            if (!String.IsNullOrEmpty(target.Kind) && Button(new Rect(1080, 625, 156, 48), "Interact [E]", primaryButtonStyle))
            {
                Interact();
            }
            GUI.Label(new Rect(42, 663, 1000, 29), saves.Status, smallStyle);
        }

        private string DemoObjective()
        {
            return CurrentValleyObjective().Text;
        }

        private void DrawConfirmation()
        {
            ScreenShade(0.61f);
            FramedPanel(new Rect(330, 245, 620, 230), PanelInk);
            GUI.Label(new Rect(356, 270, 568, 42), pendingTitle, titleStyle);
            GUI.Label(new Rect(356, 320, 568, 65), "Unsaved progress in the current session will be lost.", textStyle);
            if (Button(new Rect(356, 397, 274, 49), "Continue", primaryButtonStyle))
            { Action action = pendingAction; pendingAction = null; action(); }
            if (Button(new Rect(647, 397, 274, 49), "Cancel"))
            {
                pendingAction = null;
            }
        }

        private void DrawWorldLabels()
        {
            foreach (BuildingDefinition house in WorldLayout.Buildings)
            {
                string name = house.Name;
                if (house.Id == ShopBuildingId)
                {
                    name = "Mara's Shop";
                }
                string label = name + (!house.CanRepair ? " [LOCKED]"
                    : saves.State.repairedBuildingIds.Contains(house.Id) ? " [REPAIRED]" : " [" + house.WoodCost + " wood]");
                WorldLabel(new Vector3(house.X, 3.7f, house.Z), label);
            }
            string bridgeLabel = "BROKEN BRIDGE · Talk to Cal";
            if (saves.State.bridgeRepaired)
            {
                bridgeLabel = "BRIDGE OPEN";
            }
            WorldLabel(new Vector3(WorldLayout.BridgeX, 1.8f, (WorldLayout.RiverSouth + WorldLayout.RiverNorth) / 2f), bridgeLabel);
            WorldLabel(new Vector3(WorldLayout.MineX, 4.5f, WorldLayout.MineDoorZ + 3), "SEALED MINE");
            if (arcadeMiner != null)
            {
                WorldLabel(arcadeMiner.position + Vector3.up * 2.6f, "Eli · Arcade");
            }
            if (bridgeKeeper != null)
            {
                WorldLabel(bridgeKeeper.position + Vector3.up * 2.6f, "Cal · Bridge keeper");
            }
            if (lena != null)
            {
                WorldLabel(lena.position + Vector3.up * 2.6f, "Lena · Caretaker");
            }
            if (rowan != null)
            {
                WorldLabel(rowan.position + Vector3.up * 2.6f, "Rowan · Surveyor");
            }
            DrawValleyLabels();
        }

        private void WorldLabel(Vector3 worldPosition, string caption)
        {
            Vector3 point = sceneCamera.WorldToScreenPoint(worldPosition);
            Vector2 uiPoint = ScreenToUi(point);
            float x = uiPoint.x;
            float y = uiPoint.y;
            if (point.z < 0 || x < 130 || x > 1150 || y < 145 || y > 555)
            {
                return;
            }
            float width = tagStyle.CalcSize(new GUIContent(caption)).x + 16;
            Rect rect = new Rect(Mathf.Clamp(x - width / 2f, 20, 1260 - width), y - 15, width, 30);
            Panel(rect, PanelInk);
            GUI.Label(rect, caption, tagStyle);
        }

        private void DrawExpandedMap()
        {
            ScreenShade(0.65f);
            DrawTownMap(new Rect(385, 47, 510, 590), true);
            DrawGardenNotes();
            DrawRestorationChecklist();
            DrawResidentDirectory();
            if (Button(new Rect(535, 653, 210, 42), "Close map [N]"))
            {
                mapOpen = false;
            }
        }

        private Vector2 MiniPoint(Rect map, float x, float z)
        {
            return new Vector2(map.x + (x - WorldLayout.MinX) / (WorldLayout.MaxX - WorldLayout.MinX) * map.width,
                map.yMax - (z - WorldLayout.MinZ) / (WorldLayout.MaxZ - WorldLayout.MinZ) * map.height);
        }

        private void ConfirmIfDirty(string title, Action action)
        {
            if (!saves.HasUnsavedChanges) { action(); return; }
            pendingTitle = title; pendingAction = action;
        }

        private void OnDestroy()
        {
            if (saves != null) { saves.StateChanged -= RefreshWorld; WorldLayout.ResetLayout(); }
            if (!Application.isPlaying)
            {
                return;
            }
            DestroyExplorerFrames();
            foreach (Sprite frame in residentFrames)
                if (frame != null)
                {
                    Destroy(frame);
                }
            if (wheelTexture != null)
            {
                Destroy(wheelTexture);
            }
            if (mapIconAtlas != null)
            {
                Destroy(mapIconAtlas);
            }
            foreach (Material material in materials)
                if (material != null)
                {
                    Destroy(material);
                }
        }
    }
}
