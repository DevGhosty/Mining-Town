using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MiningTown
{
    public sealed partial class MiningTownPrototype
    {
        [Tooltip("Use the illustrated mining town when entering Play mode.")]
        [SerializeField] private bool useArtBibleScenery = true;
        private TownArtAtlas art;
        private readonly List<SpriteRenderer> lanternPictures = new List<SpriteRenderer>();

        private void BlockOutdoorScenery(Vector3 foot, float halfWidth, float halfDepth)
        {
            outdoorScenery.Add(new SceneryFootprint(foot.x, foot.z, halfWidth, halfDepth));
        }

        private SpriteRenderer Picture(string key, Transform parent, Vector3 foot, float width,
            float height = 0f, bool mirror = false)
        {
            Sprite sprite = art[key];
            var child = Group(key, parent).transform;
            child.position = foot;
            child.rotation = sceneCamera == null ? Quaternion.LookRotation(-CameraOffset, Vector3.up) : sceneCamera.transform.rotation;
            Vector3 inherited = child.lossyScale;
            float sx = width / sprite.bounds.size.x;
            float sy = height > 0 ? height / sprite.bounds.size.y : sx;
            child.localScale = new Vector3(sx / Mathf.Max(.001f, Mathf.Abs(inherited.x)),
                sy / Mathf.Max(.001f, Mathf.Abs(inherited.y)), 1);
            var view = child.gameObject.AddComponent<SpriteRenderer>();
            view.sprite = sprite;
            view.spriteSortPoint = SpriteSortPoint.Pivot;
            view.flipX = mirror;
            return view;
        }

        private SpriteRenderer GroundPicture(string key, Transform parent, Vector3 center,
            float width, float length, int order)
        {
            Sprite sprite = art[key];
            Transform child = Group(key, parent).transform;
            child.position = center - Vector3.forward * (length * .5f);
            child.rotation = Quaternion.Euler(90, 0, 0);
            Vector3 inherited = child.lossyScale;
            child.localScale = new Vector3(width / sprite.bounds.size.x / Mathf.Max(.001f, Mathf.Abs(inherited.x)),
                length / sprite.bounds.size.y / Mathf.Max(.001f, Mathf.Abs(inherited.y)), 1);
            var view = child.gameObject.AddComponent<SpriteRenderer>();
            view.sprite = sprite;
            view.sortingOrder = order;
            return view;
        }

        private static void HideGeometry(Transform root)
        {
            foreach (MeshRenderer mesh in root.GetComponentsInChildren<MeshRenderer>(true)) mesh.enabled = false;
        }

        private void DressValley()
        {
            sceneCamera.transparencySortMode = TransparencySortMode.CustomAxis;
            sceneCamera.transparencySortAxis = Vector3.forward;
            sceneCamera.allowMSAA = false;
            sceneCamera.backgroundColor = new Color(.165f, .19f, .16f);
            if (!editable)
            {
                sceneCamera.orthographicSize = 7.6f;
            }

            DressSurfaces();
            foreach (HouseView house in houses) DressHouse(house);
            foreach (GameObject bundle in bundles)
            {
                HideGeometry(bundle.transform);
                Picture("Branches", bundle.transform, bundle.transform.position + Vector3.up * .085f, 1.63f, .73f);
            }
            foreach (GameObject site in supplyViews)
            {
                HideGeometry(site.transform);
                Picture("ToolChest", site.transform, site.transform.position + Vector3.up * .07f, 1.58f);
            }
            foreach (GameObject site in landmarkViews)
            {
                HideGeometry(site.transform);
                Picture("Noticeboard", site.transform, site.transform.position + Vector3.up * .06f, 1.7f);
            }
            DressCrossing();
            DressMine();
            DressStore();
            Transform square = Group("Main Street bulletin board").transform;
            Picture("Noticeboard",square,new Vector3(-3.85f,.07f,1.25f),1.84f);
            Vector3 squareFence = new Vector3(-6f, .07f, 1.68f);
            Picture("Fence", square, squareFence, 2.12f);
            BlockOutdoorScenery(squareFence, 1.05f, .25f);
            Vector3 squareCrates = new Vector3(-6.65f, .07f, .95f);
            Picture("Crates", square, squareCrates, 1.03f);
            BlockOutdoorScenery(squareCrates, .54f, .39f);
            Picture("MeadowFlowers",square,new Vector3(-4.72f,.07f,.99f),.76f);
            Picture("Boulders",square,new Vector3(-9f,.07f,.18f),.93f);
            DrawTree(square,new Vector3(-6.8f,0,5.9f),false,3.6f);
            DrawTree(square,new Vector3(-3.4f,0,7.3f),true,3.95f);
            Picture("Boulders",square,new Vector3(-4.9f,.07f,6.4f),1.68f);
            PlantRoadVerges();
            PlantRiverbanksAndMeadows();
        }

        private void DressHouse(HouseView house)
        {
            string before = "LodgeDamaged", after = "LodgeRepaired";
            float width = 4.85f;
            bool mirrored = false;
            switch (house.Id)
            {
                case "miner": before = "MinersHouse"; after = "MinersHome"; break;
                case "ruins": before = "RuinedCabin"; break;
                case "depot": before = "DepotDamaged"; after = "DepotOpen"; width = 5.75f; break;
                case "station": before = "StationDamaged"; after = "StationOpen"; width = 5.3f; break;
                case "store": before = "StoreClosed"; after = "StoreOpen"; width = 5.45f; break;
                case "workshop": case "pump":
                    before = "WorksDamaged"; after = "WorksRepaired"; width = 5.25f;
                    mirrored = house.Id == "pump"; break;
                case "cottage": case "forester": mirrored = true; break;
            }
            Transform root = house.Root;
            HideGeometry(root);
            Vector3 foot = root.TransformPoint(new Vector3(0, .065f, -1.4f));
            width *= Mathf.Abs(root.lossyScale.x);
            GroundPicture("GroundShadow", root, foot + new Vector3(.14f,.015f,.98f), width * 1.08f, 3.15f, -16);
            GroundPicture("PorchEarth", root, foot + new Vector3(0,.003f,-.10f), width*1.48f, 3.52f, -22);
            house.OldPicture = Picture(before, house.Broken.transform, foot, width, 0, mirrored);
            if (house.Definition.CanRepair)
            {
                house.NewPicture = Picture(after, house.Restored.transform, foot, width, 0, mirrored);
                house.RestoredPicture = art[after];
                house.LitPicture = art[after + "Lit"];
                GroundPicture("LimestoneSteps",house.Restored.transform,foot + new Vector3(0,.01f,-.92f),1.48f,1.58f,-12);
            }

            Vector3 fence = root.TransformPoint(new Vector3(-3.25f, .07f, .30f));
            Picture("Fence", root, fence, 2.05f);
            BlockOutdoorScenery(fence, 1.03f, .25f);
            Picture("MeadowFlowers", root, root.TransformPoint(new Vector3(-2.7f,.07f,-.35f)), .85f);
            Picture("Sedge", root, root.TransformPoint(new Vector3(2.65f,.065f,.35f)), .86f);
            if (house.Id == "station" || house.Id == "pump")
            {
                Picture("Switchbox", root, root.TransformPoint(new Vector3(-2.75f, .07f, -1.2f)), 1.0f);
            }
            else
            {
                Picture(house.Id == "ruins" ? "Boulders" : "Barrel", root, root.TransformPoint(new Vector3(2.54f, .075f, -.73f)), house.Id == "ruins" ? 1.7f : .82f);
            }
            if (house.Id == "store" || house.Id == "depot" || house.Id == "workshop")
            {
                Vector3 crates = root.TransformPoint(new Vector3(-2.7f, .07f, -1.65f));
                Picture("Crates", root, crates, 1.28f);
                BlockOutdoorScenery(crates, .64f, .44f);
            }
            if (house.Id == "forester")
            {
                Picture("Noticeboard", house.Restored.transform, root.TransformPoint(new Vector3(-2.4f, .07f, -2.4f)), 1.2f);
            }
            DrawTree(root, root.TransformPoint(new Vector3(-3.95f,0,2.25f)), house.Id == "miner" || house.Id == "lodge", 3.75f);
            DrawTree(root, root.TransformPoint(new Vector3(3.35f,0,2.8f)), house.Id == "cottage", 3.22f);
        }

        private void DrawTree(Transform parent, Vector3 point, bool broadleaf, float height, bool solidTrunk = true)
        {
            string key = broadleaf ? "Oak" : "Fir";
            Sprite tree = art[key];
            float width = height * tree.bounds.size.x / tree.bounds.size.y;
            GroundPicture("GroundShadow", parent, point + new Vector3(.19f,.059f,.15f), width*.86f, width*.43f, -16);
            Picture(key, parent, point + Vector3.up*.072f, width, height, point.x + point.z > 0f);
            if (solidTrunk)
            {
                float trunk = Mathf.Clamp(width * .16f, .34f, .62f);
                BlockOutdoorScenery(point, trunk, trunk * .85f);
            }
        }

        private void BuildIllustratedLamp(float x, float z)
        {
            Vector3 foot = new Vector3(x, .07f, z);
            var view = Picture("LampCold", transform, foot, 1.10f, 2.65f);
            lanternPictures.Add(view);
            GameObject pool = GroundPicture("LampPool", transform, foot + new Vector3(.38f,.02f,-.24f),
                3.15f, 2.4f, -13).gameObject;
            valleyLamps.Add(pool);
        }

        private void UpdatePoweredArt(bool powered)
        {
            foreach (SpriteRenderer lamp in lanternPictures) lamp.sprite = art[powered ? "LampLit" : "LampCold"];
            foreach (HouseView house in houses)
                if (house.NewPicture != null)
                {
                    house.NewPicture.sprite = powered ? house.LitPicture : house.RestoredPicture;
                }
        }

        private void FadeRoofOverPlayer()
        {
            Vector3 head = player.position + Vector3.up * .44f;
            foreach (HouseView house in houses)
            {
                SpriteRenderer face = house.Restored.activeSelf ? house.NewPicture : house.OldPicture;
                if (face == null)
                {
                    continue;
                }
                Vector3 local = face.transform.InverseTransformPoint(head);
                Bounds bounds = face.sprite.bounds;
                bool behind = player.position.z > face.transform.position.z + .15f
                    && Mathf.Abs(local.x) < bounds.extents.x && local.y > 0 && local.y < bounds.max.y;
                float alpha = behind ? .49f : 1f;
                Color tint = face.color;
                if (Mathf.Approximately(tint.a, alpha))
                {
                    continue;
                }
                tint.a = Mathf.MoveTowards(tint.a,alpha,Time.unscaledDeltaTime * 4);
                face.color = tint;
            }
        }

        private void DressCrossing()
        {
            Vector3 center = new Vector3(WorldLayout.BridgeX,.09f,(WorldLayout.RiverNorth + WorldLayout.RiverSouth) * .5f);
            float length = WorldLayout.RiverNorth - WorldLayout.RiverSouth + .9f;
            float width = WorldLayout.BridgeHalfWidth * 2 + .6f;
            HideGeometry(brokenBridge.transform);
            HideGeometry(fixedBridge.transform);
            GroundPicture("BridgeBroken", brokenBridge.transform, center, width, length, -5);
            GroundPicture("BridgeWhole", fixedBridge.transform, center, width, length, -5);
        }

        private void DressMine()
        {
            Transform mine = mineCliff.parent;
            if (mine == null || mine == transform)
            {
                mine = mineCliff;
            }
            HideGeometry(mine);
            float x = WorldLayout.MineX, z = WorldLayout.MineFront;
            Picture("Boulders",mine,new Vector3(x-2.35f,.075f,z+3.25f),4.75f);
            Picture("Boulders",mine,new Vector3(x+2.65f,.075f,z+3.75f),4.9f,0,true);
            DrawTree(mine,new Vector3(x-2.68f,0,z+5.63f),false,3.65f);
            DrawTree(mine,new Vector3(x+2.72f,0,z+6.05f),false,4.2f);
            Picture("MinePortal", mine, new Vector3(x,.07f,z), WorldLayout.MineHalfWidth * 2.07f);
            Vector3 westBoulders = new Vector3(x - 4.15f, .07f, z + 1.1f);
            Vector3 eastBoulders = new Vector3(x + 4.42f, .07f, z + 2.35f);
            Vector3 cart = new Vector3(x + 3.17f, .07f, z - .63f);
            Picture("Boulders", mine, westBoulders, 2.7f);
            Picture("Boulders", mine, eastBoulders, 3.1f, 0, true);
            Picture("OreCart", mine, cart, 1.4f);
            BlockOutdoorScenery(westBoulders, 1.04f, .62f);
            BlockOutdoorScenery(eastBoulders, 1.17f, .65f);
            BlockOutdoorScenery(cart, .76f, .55f);
            Picture("LampLit", mine, new Vector3(x-2.2f,.07f,z-.52f), .76f, 1.88f);
            GroundPicture("LampPool", mine, new Vector3(x-1.6f,.095f,z-.99f), 2.65f, 1.95f, -13);
        }

        private void DressStore()
        {
            Transform room = shopInterior.transform;
            Shape("Shop surroundings",PrimitiveType.Cube,new Vector3(0,-.24f,0),new Vector3(90,.08f,55),
                Colored(new Color(.135f,.118f,.105f)),room);
            foreach (MeshRenderer mesh in room.GetComponentsInChildren<MeshRenderer>(true))
            {
                switch (mesh.name)
                {
                    case "Back wall": case "Shelf": case "Seed jar": case "Shop counter":
                    case "Countertop": case "Mara's ledger": mesh.enabled = false; break;
                }
            }
            Picture("ShopShelves", room, shopCenter + new Vector3(0,.07f,3.52f), 8.8f, 3.23f);
            Vector3 counterFoot = shopCenter + new Vector3(0,.075f,.99f);
            Picture("ShopCounter", room, counterFoot, 7.45f, 1.60f);
            HideGeometry(shopSeedPacket.transform);
            Vector3 packet = counterFoot + Vector3.right*1.52f + sceneCamera.transform.up * .91f;
            Picture("BeanPacket", shopSeedPacket.transform, packet, .53f).sortingOrder = 1;
            Picture("Barrel", room, shopCenter + new Vector3(-3.65f,.07f,-.05f), .87f);
            Picture("Crates", room, shopCenter + new Vector3(3.60f,.07f,-.22f), 1.06f);
            shopScenery.Add(new SceneryFootprint(-3.65f, -.05f, .46f, .40f));
            shopScenery.Add(new SceneryFootprint(3.60f, -.22f, .56f, .40f));
        }

        private void PlantRoadVerges()
        {
            Transform set = Group("Stone and grass verges").transform;
            var random = new System.Random(224);
            foreach (MeshRenderer road in roads)
            {
                if (road == null || !IsOriginalRoad(road.name))
                {
                    continue;
                }
                Transform t = road.transform;
                Vector3 scale = t.lossyScale;
                bool eastWest = scale.x > scale.z;
                float length = eastWest ? scale.x : scale.z;
                float halfWidth = (eastWest ? scale.z : scale.x) * .5f;
                Vector3 along = eastWest ? t.right : t.forward;
                Vector3 across = eastWest ? t.forward : t.right;
                for (float d = -length*.45f; d < length*.48f; d += 1.9f + (float)random.NextDouble()*2.4f)
                {
                    float side = random.Next(2) == 0 ? -1f : 1f;
                    Vector3 point = t.position + along*d + across*(side * (halfWidth + .16f + (float)random.NextDouble()*.38f));
                    point.y = .065f;
                    if (IsOnRoad(point) || !WorldLayout.IsWalkable(point.x, point.z, false))
                    {
                        continue;
                    }
                    int pick = random.Next(5);
                    string key = pick == 0 ? "MeadowFlowers" : pick == 1 ? "Boulders" : "Sedge";
                    Picture(key, set, point, .43f + (float)random.NextDouble()*.32f, 0, side < 0);
                }
            }
        }

        private void PlantRiverbanksAndMeadows()
        {
            Transform set = Group("Riverbank and meadow details").transform;
            var random = new System.Random(1933);
            for (int bank = 0; bank < 2; bank++)
            {
                float bankZ = bank == 0 ? WorldLayout.RiverSouth : WorldLayout.RiverNorth;
                for (float x = WorldLayout.MinX - 15f; x < WorldLayout.MaxX + 15f; x += 1.95f + (float)random.NextDouble()*1.65f)
                {
                    if (Mathf.Abs(x - WorldLayout.BridgeX) < WorldLayout.BridgeHalfWidth + 1.2f)
                    {
                        continue;
                    }
                    float inset = .02f + (float)random.NextDouble()*.65f;
                    Vector3 foot = new Vector3(x, .07f, bankZ + (bank == 0 ? -inset : inset));
                    bool stones = random.Next(4) == 0;
                    Picture(stones ? "Boulders" : "Sedge", set, foot, stones ? 1.15f : .78f, 0, random.Next(2) == 0);
                }
            }
            for (float z = WorldLayout.MinZ - 3; z < WorldLayout.MaxZ + 4; z += 5.9f)
                for (float x = WorldLayout.MinX - 2; x < WorldLayout.MaxX + 4; x += 5.4f)
                {
                    float px = x + (float)random.NextDouble()*3.5f;
                    float pz = z + (float)random.NextDouble()*3.4f;
                    Vector3 point = new Vector3(px, .065f, pz);
                    if (pz > WorldLayout.RiverSouth - .5f && pz < WorldLayout.RiverNorth + .5f)
                    {
                        continue;
                    }
                    if (IsOnRoad(point) || !WorldLayout.IsWalkable(px, pz, true))
                    {
                        continue;
                    }
                    bool outlying = px < -32 || px > 28 || pz > 37;
                    if (outlying && random.Next(5) == 0 && FarFromValleyTargets(px, pz))
                    {
                        DrawTree(set, new Vector3(px, 0, pz), random.Next(4) == 0, 2.6f + (float)random.NextDouble() * 1.7f);
                    }
                    else
                    {
                        Picture(random.Next(3) == 0 ? "MeadowFlowers" : "Sedge", set, point, .48f + (float)random.NextDouble() * .51f, 0, random.Next(2) == 0);
                    }
                }
        }
    }
}
