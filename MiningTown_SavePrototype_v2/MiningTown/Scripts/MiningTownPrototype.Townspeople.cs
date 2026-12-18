using System.Collections.Generic;
using UnityEngine;

namespace MiningTown
{
    public sealed partial class MiningTownPrototype
    {
        private readonly TownNpcSession conversation = new TownNpcSession();
        private readonly SpriteRenderer[] townspeople = new SpriteRenderer[TownDialogue.People.Length];
        private readonly Sprite[,] residentFrames = new Sprite[TownDialogue.People.Length, 2];
        private Texture2D residentsAtlas;
        private GameObject shopInterior, shopSeedPacket, gardenGrowth;
        private Vector3 shopCenter;
        private Vector2 shopWalk;
        private static readonly Color[] ResidentColors =
        {
            new Color(.47f,.81f,.84f), new Color(.94f,.63f,.49f), new Color(.93f,.77f,.45f),
            new Color(.68f,.84f,.54f), new Color(.69f,.67f,.91f)
        };

        private void BuildTownspeople()
        {
            BuildStoreInterior();
            BuildBeanRow();
            residentsAtlas = art == null ? null : Resources.Load<Texture2D>(TownArtAtlas.Folder + "Residents");
            if (residentsAtlas == null)
            {
                residentsAtlas = Resources.Load<Texture2D>("MiningTownNPC/Townspeople");
            }
            int frameSize = residentsAtlas == null ? 0 : residentsAtlas.height / 2;
            Transform group = Group("Townspeople").transform;
            foreach (TownspersonProfile person in TownDialogue.People)
            {
                int column = (int)person.Id;
                GameObject actor = Group(person.Name + " - " + person.Role, group);
                SpriteRenderer sprite = actor.AddComponent<SpriteRenderer>();
                townspeople[column] = sprite;
                sprite.spriteSortPoint = SpriteSortPoint.Pivot;
                if (residentsAtlas == null)
                {
                    Shape("Coat", PrimitiveType.Capsule, new Vector3(0,.7f,0), new Vector3(.55f,.56f,.55f),
                        Colored(ResidentColors[column]), actor.transform);
                    Shape("Head", PrimitiveType.Sphere, new Vector3(0,1.43f,0), Vector3.one * .46f, cream, actor.transform);
                    continue;
                }
                actor.transform.rotation = sceneCamera.transform.rotation;
                for (int frame = 0; frame < 2; frame++)
                {
                    residentFrames[column, frame] = Sprite.Create(residentsAtlas,
                        new Rect(column * frameSize, (1 - frame) * frameSize, frameSize, frameSize), new Vector2(.5f, .035f),
                        18f * frameSize / 32f, 0, SpriteMeshType.FullRect);
                }
                sprite.sprite = residentFrames[column, 0];
            }
        }

        private void BuildStoreInterior()
        {
            shopCenter = new Vector3(WorldLayout.MaxX + 48, 0, WorldLayout.MinZ - 32);
            shopInterior = Group("General Store - interior");
            Transform room = shopInterior.transform;
            room.position = shopCenter;
            Material boards = Colored(new Color(.42f,.27f,.20f));
            Material lightBoards = Colored(new Color(.53f,.35f,.25f));
            for (int i = 0; i < 11; i++)
                Shape("Floorboard", PrimitiveType.Cube, new Vector3(-4f + i * .8f, -.08f, 0),
                    new Vector3(.79f,.16f,7.2f), i % 3 == 0 ? boards : lightBoards, room);
            Shape("Back wall", PrimitiveType.Cube, new Vector3(0,1.1f,3.55f), new Vector3(8.8f,2.2f,.22f), timber, room);
            for (int side = -1; side <= 1; side += 2)
            {
                Shape("Side wall", PrimitiveType.Cube, new Vector3(side * 4.34f,.48f,0), new Vector3(.18f,.96f,7.2f), boards, room);
                Shape("Shelf", PrimitiveType.Cube, new Vector3(side * 2.65f,1.22f,3.08f), new Vector3(2.4f,.16f,.65f), lightBoards, room);
                for (int i = 0; i < 4; i++)
                    Shape("Seed jar", PrimitiveType.Cylinder, new Vector3(side * 2.65f - .7f + i * .45f,1.52f,3.0f),
                        new Vector3(.25f,.24f,.25f), i % 2 == 0 ? cream : foliage, room);
            }
            Shape("Shop counter", PrimitiveType.Cube, new Vector3(0,.48f,1.35f), new Vector3(7.3f,.96f,.7f), boards, room);
            Shape("Countertop", PrimitiveType.Cube, new Vector3(0,1.01f,1.35f), new Vector3(7.5f,.12f,.88f), lightBoards, room);
            Shape("Mara's ledger", PrimitiveType.Cube, new Vector3(-1.7f,1.10f,1.23f), new Vector3(.6f,.08f,.39f), cream, room);
            shopSeedPacket = Group("Last packet of runner beans", room);
            shopSeedPacket.transform.localPosition = new Vector3(1.52f,1.11f,1.15f);
            Shape("Folded seed envelope", PrimitiveType.Cube, Vector3.zero, new Vector3(.49f,.08f,.36f), cream, shopSeedPacket.transform);
            Shape("Green paper band", PrimitiveType.Cube, new Vector3(0,.048f,0), new Vector3(.14f,.025f,.36f), foliage, shopSeedPacket.transform);
            Shape("Door mat", PrimitiveType.Cube, new Vector3(0,.04f,-2.9f), new Vector3(1.95f,.08f,.84f), foliage, room);
            shopInterior.SetActive(false);
        }

        private void BuildBeanRow()
        {
            Transform plot = Group("Community bean row").transform;
            plot.position = new Vector3(12.5f,0,-33);
            Material soil = Colored(new Color(.30f,.22f,.16f));
            Shape("Prepared soil", PrimitiveType.Cube, new Vector3(0,.06f,0), new Vector3(2.1f,.1f,4), soil, plot);
            gardenGrowth = Group("Planted bean vines", plot);
            Material leaf = Colored(new Color(.42f,.65f,.31f));
            for (int i = 0; i < 4; i++)
            {
                float z = -1.45f + i * .94f;
                Shape("Bean pole", PrimitiveType.Cube, new Vector3(0,.50f,z), new Vector3(.09f,1,.09f), timber, plot);
                Shape("Young vine", PrimitiveType.Cylinder, new Vector3(.08f,.32f,z), new Vector3(.12f,.30f,.12f), foliage, gardenGrowth.transform);
                Shape("Bean leaves", PrimitiveType.Sphere, new Vector3(.1f,.51f,z), new Vector3(.63f,.24f,.35f), leaf, gardenGrowth.transform);
            }
        }

        private static Vector3 BesideDoor(string id, float right, float outward)
        {
            BuildingDefinition h = WorldLayout.FindBuilding(id);
            Vector2 normal = new Vector2(h.DoorX - h.X, h.DoorZ - h.Z).normalized;
            return new Vector3(h.DoorX - normal.y * right + normal.x * outward, .08f,
                h.DoorZ + normal.x * right + normal.y * outward);
        }

        private Vector3 OutdoorSpot(Townsperson person)
        {
            switch (person)
            {
                case Townsperson.Cal: return new Vector3(WorldLayout.BridgeX + 2.25f, .08f, WorldLayout.BridgeApproachZ - 1);
                case Townsperson.Mara: return BesideDoor("store", -2.3f, .6f);
                case Townsperson.Eli: return new Vector3(WorldLayout.MineX, .08f, WorldLayout.MineDoorZ);
                case Townsperson.Nora:
                    if (saves.State.gardenPromised && !conversation.NoraStillAtHouse)
                    {
                        return new Vector3(13.3f, .08f, -30);
                    }
                    return BesideDoor("miner", -2.4f, 1.65f);
                default: return BesideDoor("station", -2.6f, 1.2f);
            }
        }

        private bool MaraIsInside { get { return ExpansionRules.Repaired(saves.State, "store"); } }
        private void RefreshTownspeople()
        {
            if (gardenGrowth == null)
            {
                return;
            }
            gardenGrowth.SetActive(saves.State.beansPlanted);
            shopInterior.SetActive(conversation.InStore);
            mineInterior.SetActive(conversation.InMine);
            counterAxe.SetActive(!saves.State.ownsAxe);
            shopSeedPacket.SetActive(!saves.State.beanSeedsPurchased);
            foreach (TownspersonProfile person in TownDialogue.People)
            {
                bool atCounter = person.Id == Townsperson.Mara && MaraIsInside;
                var actor = townspeople[(int)person.Id];
                if (person.Id == Townsperson.Eli)
                {
                    actor.transform.position = mineCenter + EliAtLanding;
                    actor.gameObject.SetActive(conversation.InMine);
                }
                else
                {
                    actor.transform.position = atCounter ? shopCenter + new Vector3(0,.08f,2.47f) : OutdoorSpot(person.Id);
                    actor.gameObject.SetActive(atCounter ? conversation.InStore : !conversation.Indoors);
                }
            }
        }

        private void AnimateTownspeople()
        {
            if (residentsAtlas == null)
            {
                return;
            }
            foreach (TownspersonProfile person in TownDialogue.People)
            {
                int col = (int)person.Id;
                int frame = (Time.unscaledTime + col * .53f) % 3.7f < .17f ? 1 : 0;
                townspeople[col].sprite = residentFrames[col, frame];
            }
        }

        private void ConsiderTownspeople(ref Target target, ref float best)
        {
            foreach (TownspersonProfile person in TownDialogue.People)
            {
                if (person.Id == Townsperson.Mara && MaraIsInside)
                {
                    continue;
                }
                if (person.Id == Townsperson.Eli)
                {
                    continue;
                }
                Vector3 spot = OutdoorSpot(person.Id);
                float distance = Distance(spot.x, spot.z);
                if (distance >= best)
                {
                    continue;
                }
                best = distance;
                target = new Target { Kind = "npc", Person = person.Id, Prompt = "[E] Talk to " + person.Name + "  /  " + person.Role };
            }
        }

        private void TalkTo(Townsperson id)
        {
            if (conversation.StartTalking(id, saves.State))
            {
                recentActionAt = Time.unscaledTime;
            }
        }

        private bool ApplyNpcAction(TownAction action)
        {
            switch (action)
            {
                case TownAction.RepairBridge: return RepairBridgeWithCue();
                case TownAction.ReopenStore: return RepairBuildingWithCue("store");
                case TownAction.RestorePower: return RestorePowerWithCue();
                default: return saves.ChangeTown(action);
            }
        }

        private void SelectReply(int index)
        {
            bool wasInside = conversation.Indoors;
            if (!conversation.Choose(index, saves.State, ApplyNpcAction))
            {
                return;
            }
            recentActionAt = Time.unscaledTime;
            if (ElectionPlaying) { BeginElection(); return; }
            if (conversation.Mode == NpcMode.PlayingMinecart)
            {
                OpenMinecart();
            }
            ApplyNpcLocation(wasInside);
        }

        private void ApplyNpcLocation(bool wasInside)
        {
            if (conversation.Indoors != wasInside)
            {
                if (conversation.InStore)
                {
                    shopWalk = new Vector2(0, -1.9f);
                    player.position = shopCenter + new Vector3(shopWalk.x, 1, shopWalk.y);
                    sceneCamera.orthographicSize = 5.25f;
                    sceneCamera.transform.position = shopCenter + CameraOffset + (art == null ? Vector3.zero : Vector3.forward);
                }
                else if (conversation.InMine)
                {
                    mineWalk = new Vector2(0, -2.86f);
                    player.position = mineCenter + new Vector3(mineWalk.x, 1, mineWalk.y);
                    sceneCamera.orthographicSize = 5.5f;
                    sceneCamera.transform.position = mineCenter + CameraOffset + Vector3.forward * 1.12f;
                }
                else
                {
                    player.position = StatePosition();
                    sceneCamera.orthographicSize = gameplayCameraSize;
                    SnapCamera();
                }
            }
            RefreshTownspeople();
        }

        private void BackFromNpc()
        {
            bool wasInside = conversation.Indoors;
            conversation.BackOut(saves.State);
            ApplyNpcLocation(wasInside);
        }

        private bool NearCounter { get { return shopWalk.y >= -.1f && Mathf.Abs(shopWalk.x) < 2.2f; } }
        private bool NearShopDoor { get { return shopWalk.y <= -1.85f && Mathf.Abs(shopWalk.x) < 1.35f; } }
        private readonly List<SceneryFootprint> shopScenery = new List<SceneryFootprint>();
        private static readonly Rect ShopWalkArea = Rect.MinMaxRect(-3.8f, -2.95f, 3.8f, .55f);

        private void MoveInside(ref Vector2 walk, Vector3 center, Rect area, List<SceneryFootprint> scenery)
        {
            Vector2 move = PrototypeInput.Movement();
            float step = 4.2f * Mathf.Min(Time.deltaTime, .05f);
            float x = Mathf.Clamp(walk.x + move.x * step, area.xMin, area.xMax);
            if (!SceneryFootprint.BlocksStep(scenery, walk.x, walk.y, x, walk.y))
            {
                walk.x = x;
            }
            float z = Mathf.Clamp(walk.y + move.y * step, area.yMin, area.yMax);
            if (!SceneryFootprint.BlocksStep(scenery, walk.x, walk.y, walk.x, z))
            {
                walk.y = z;
            }
            player.position = center + new Vector3(walk.x, 1, walk.y);
            if (move.sqrMagnitude > 0)
            {
                recentActionAt = Time.unscaledTime;
            }
        }

        private void UseStore()
        {
            if (NearCounter)
            {
                TalkTo(Townsperson.Mara);
            }
            else if (NearShopDoor)
            {
                BackFromNpc();
            }
        }

        private bool HandleNpcInput()
        {
            if (conversation.Mode == NpcMode.Exploring)
            {
                return false;
            }
            if (MinecartSpinning) { UpdateWheelSpin(); return true; }
            if (PrototypeInput.SkipCutscenePressed()) { BackFromNpc(); return true; }
            if (conversation.Talking)
            {
                int choice = PrototypeInput.ReplyPressed();
                if (choice >= 0)
                {
                    SelectReply(choice);
                }
            }
            else if (minecartOpen)
            {
                UseWheelKeys(PrototypeInput.ReplyPressed());
            }
            else if (conversation.Mode == NpcMode.ShopStock)
            {
                if (PrototypeInput.ReplyPressed() == 0)
                {
                    saves.ChangeTown(TownAction.BuyAxe);
                }
            }
            else if (conversation.Mode == NpcMode.InsideMine)
            {
                MoveInside(ref mineWalk, mineCenter, MineWalkArea, mineScenery);
                if (PrototypeInput.InteractPressed())
                {
                    UseMineLanding();
                }
            }
            else if (conversation.Mode == NpcMode.InsideStore)
            {
                MoveInside(ref shopWalk, shopCenter, ShopWalkArea, shopScenery);
                if (PrototypeInput.InteractPressed())
                {
                    UseStore();
                }
            }
            return true;
        }
    }
}
