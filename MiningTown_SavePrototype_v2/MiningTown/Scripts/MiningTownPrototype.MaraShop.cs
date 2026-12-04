using UnityEngine;

namespace MiningTown
{
    public sealed partial class MiningTownPrototype
    {
        private const string ShopBuildingId = "workshop";
        private const float ShopHalfWidth = 4.25f;
        private const float ShopFront = -3.45f;
        // Leave room for the tilted player sprite in front of the counter.
        private const float ShopCounter = 0.15f;
        private static readonly Vector3 ShopRoomPosition = new Vector3(100f, 0f, 0f);
        private static readonly Vector3 ShopDoorPosition = new Vector3(0f, 0f, ShopFront);
        private static readonly Vector3 ShopCounterPosition = new Vector3(0f, 0f, ShopCounter);

        private Transform maraOutside;
        private GameObject maraShopRoom;
        private float outsideCameraSize;
        private bool maraStoryOpen;

        private bool MaraShopRepaired => saves.State.repairedBuildingIds.Contains(ShopBuildingId);

        private bool IsInMaraShop =>
            npcInteractionState == NpcInteractionState.InMaraShop ||
            npcInteractionState == NpcInteractionState.TalkingToMaraInside;

        private void PlaceMaraOutside()
        {
            HouseView shop = houses.Find(house => house.Id == ShopBuildingId);
            if (shop == null)
            {
                return;
            }
            Vector3 position = shop.Root.TransformPoint(new Vector3(1.3f, 0.05f, -2.65f));
            maraOutside = PlaceResident("Mara", position, new Color(1f, 0.77f, 0.84f), ResidentPortrait.Mara);
            UpdateMaraOutside();
        }

        private void UpdateMaraOutside()
        {
            if (maraOutside != null)
            {
                maraOutside.gameObject.SetActive(!MaraShopRepaired);
            }
        }

        private void EnterMaraShop()
        {
            if (!MaraShopRepaired)
            {
                return;
            }
            if (maraShopRoom == null)
            {
                BuildMaraShopRoom();
            }

            // The saved position stays at the storefront so saves always load into the town.
            npcInteractionState = NpcInteractionState.InMaraShop;
            maraShopRoom.SetActive(true);
            player.position = ShopRoomPosition + ShopDoorPosition + Vector3.up + Vector3.forward * 0.45f;
            if (sceneCamera != null)
            {
                outsideCameraSize = sceneCamera.orthographicSize;
                sceneCamera.orthographicSize = 5.35f;
                sceneCamera.transform.position = ShopRoomPosition + CameraOffset;
            }
        }

        private void LeaveMaraShop()
        {
            if (!IsInMaraShop)
            {
                return;
            }

            npcInteractionState = NpcInteractionState.Idle;
            maraShopRoom.SetActive(false);
            player.position = StatePosition();
            if (sceneCamera != null)
            {
                sceneCamera.orthographicSize = outsideCameraSize;
            }
            SnapCamera();
        }

        private void UpdateMaraShop()
        {
            if (PrototypeInput.SkipCutscenePressed())
            {
                if (npcInteractionState == NpcInteractionState.TalkingToMaraInside)
                {
                    npcInteractionState = NpcInteractionState.InMaraShop;
                }
                else
                {
                    LeaveMaraShop();
                }
                return;
            }

            if (npcInteractionState == NpcInteractionState.TalkingToMaraInside)
            {
                return;
            }
            Vector2 input = PrototypeInput.Movement();
            MoveInsideMaraShop(input * (4f * Mathf.Min(Time.deltaTime, 0.05f)));

            if (PrototypeInput.InteractPressed())
            {
                InteractInsideMaraShop();
            }
        }

        private void MoveInsideMaraShop(Vector2 step)
        {
            Vector3 previous = player.position;
            Vector3 position = player.position - ShopRoomPosition;
            position.x = Mathf.Clamp(position.x + step.x, -ShopHalfWidth, ShopHalfWidth);
            position.z = Mathf.Clamp(position.z + step.y, ShopFront, ShopCounter);
            player.position = ShopRoomPosition + position;
            if (player.position != previous)
            {
                saves.RecordActivePlay(Time.unscaledDeltaTime);
            }
        }

        private bool NearShopSpot(Vector3 spot)
        {
            Vector3 position = player.position - ShopRoomPosition;
            return Vector2.Distance(new Vector2(position.x, position.z), new Vector2(spot.x, spot.z)) < 1.35f;
        }

        private void InteractInsideMaraShop()
        {
            if (NearShopSpot(ShopDoorPosition))
            {
                LeaveMaraShop();
            }
            else if (NearShopSpot(ShopCounterPosition))
            {
                maraStoryOpen = false;
                npcInteractionState = NpcInteractionState.TalkingToMaraInside;
            }
        }

        private void DrawMaraShop()
        {
            if (npcInteractionState == NpcInteractionState.TalkingToMaraInside)
            {
                string line = string.Format(ValleyDialogue.MaraSeeds, TownNpcRules.SeedPrice);
                if (saves.State.beansPlanted)
                {
                    line = ValleyDialogue.MaraPlanted;
                }
                else if (saves.State.beanSeedsPurchased)
                {
                    line = ValleyDialogue.MaraSold;
                }
                if (maraStoryOpen)
                {
                    line = MaraDialogue.CounterStory;
                }
                DrawNpcDialoguePanel("MARA'S SHOP", "Mara, shopkeeper", line, maraOutside);
                if (!saves.State.beanSeedsPurchased && !maraStoryOpen)
                {
                    DrawTownAction(262, "Buy bean seeds", TownAction.BuySeeds);
                }
                string storyLabel = "Ask about the shop";
                if (maraStoryOpen)
                {
                    storyLabel = "Back";
                }
                if (Button(new Rect(519, 592, 242, 42), storyLabel))
                {
                    maraStoryOpen = !maraStoryOpen;
                }
                if (Button(new Rect(776, 592, 242, 42), "See you later [Esc]"))
                {
                    npcInteractionState = NpcInteractionState.InMaraShop;
                }
                return;
            }

            string prompt = "Walk up to the counter to talk to Mara. Esc exits the shop.";
            if (NearShopSpot(ShopDoorPosition))
            {
                prompt = "[E] Leave shop";
            }
            else if (NearShopSpot(ShopCounterPosition))
            {
                prompt = "[E] Talk to Mara";
            }
            FramedPanel(new Rect(24, 620, 1232, 76), PanelInk);
            GUI.Label(new Rect(38, 636, 1000, 40), prompt, headingStyle);
            if ((NearShopSpot(ShopDoorPosition) || NearShopSpot(ShopCounterPosition)) && Button(new Rect(1094, 635, 144, 38), "Interact [E]", primaryButtonStyle))
            {
                InteractInsideMaraShop();
            }
        }

        private void DrawMaraOutsideDialogue()
        {
            int cost = WorldLayout.FindBuilding(ShopBuildingId).WoodCost;
            DrawNpcDialoguePanel("MARA'S SHOP", "Mara, shopkeeper", string.Format(MaraDialogue.Closed, cost, saves.State.wood), maraOutside);
            GUI.enabled = saves.State.wood >= cost;
            bool repair = Button(new Rect(262, 592, 242, 42), "Repair shop");
            GUI.enabled = true;
            if (repair)
            {
                RepairHouseWithCue(ShopBuildingId);
                if (MaraShopRepaired)
                {
                    npcInteractionState = NpcInteractionState.Idle;
                }
                return;
            }
            if (Button(new Rect(519, 592, 242, 42), "See you later [Esc]"))
            {
                npcInteractionState = NpcInteractionState.Idle;
            }
        }

        private void BuildMaraShopRoom()
        {
            maraShopRoom = Group("Mara's shop interior");
            Transform room = maraShopRoom.transform;
            room.position = ShopRoomPosition;
            Material darkWood = Colored(new Color(0.32f, 0.21f, 0.16f));
            Material honeyWood = Colored(new Color(0.64f, 0.45f, 0.30f));
            Material floorWood = Colored(new Color(0.56f, 0.38f, 0.27f));
            Material wall = Colored(new Color(0.41f, 0.30f, 0.23f));
            Material rug = Colored(new Color(0.29f, 0.44f, 0.42f));
            Material lamps = Colored(new Color(0.98f, 0.72f, 0.32f));

            for (int plank = 0; plank < 10; plank++)
            {
                Material finish = floorWood;
                if (plank % 3 == 1)
                {
                    finish = honeyWood;
                }
                Shape("Floorboard", PrimitiveType.Cube, new Vector3(-4.05f + plank * 0.9f, -0.13f, 0),
                    new Vector3(0.9f, 0.2f, 8f), finish, room);
            }
            Shape("Back wall", PrimitiveType.Cube, new Vector3(0, 0.9f, 4f), new Vector3(9f, 1.8f, 0.25f), wall, room);
            for (int side = -1; side <= 1; side += 2)
            {
                Shape("Side wall", PrimitiveType.Cube, new Vector3(side * 4.5f, 0.5f, 0),
                    new Vector3(0.22f, 1f, 8f), wall, room);
                Shape("Shelf", PrimitiveType.Cube, new Vector3(side * 2.85f, 0.7f, 3.45f),
                    new Vector3(2.6f, 1.4f, 0.58f), darkWood, room);
                for (int crate = 0; crate < 3; crate++)
                    Shape("Shelf stock", PrimitiveType.Cube, new Vector3(side * (2.2f + crate * 0.62f), 1.54f, 3.4f),
                        new Vector3(0.43f, 0.29f, 0.43f), honeyWood, room);
            }
            Shape("Counter base", PrimitiveType.Cube, new Vector3(0, 0.44f, 1.81f),
                new Vector3(8.9f, 0.88f, 0.62f), darkWood, room);
            Shape("Counter top", PrimitiveType.Cube, new Vector3(0, 0.94f, 1.81f),
                new Vector3(9f, 0.12f, 0.75f), honeyWood, room);
            Shape("Counter lamp", PrimitiveType.Cube, new Vector3(-1.38f, 1.14f, 1.81f),
                new Vector3(0.22f, 0.30f, 0.22f), lamps, room);
            Shape("Welcome mat", PrimitiveType.Cube, new Vector3(0, 0.01f, -3.4f),
                new Vector3(1.9f, 0.05f, 0.65f), rug, room);

            Transform mara = PlaceResident("Mara behind the counter", ShopRoomPosition + new Vector3(0, 0.05f, 2.8f),
                new Color(1f, 0.77f, 0.84f), ResidentPortrait.Mara);
            mara.SetParent(room, true);
        }
    }
}
