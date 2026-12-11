using UnityEngine;

namespace MiningTown
{
    public sealed partial class MiningTownPrototype
    {
        private SaveData hudState;
        private int displayedWood, displayedHonor;
        private string displayedCoins;
        private float woodChangedAt, honorChangedAt, coinsChangedAt;

        private void DrawHud()
        {
            UpdateHudValues();
            DrawHudCounter(23, "Wood", displayedWood.ToString(), woodChangedAt);
            DrawHudCounter(72, "Coins", TownEconomy.Display(displayedCoins), coinsChangedAt);
            DrawHudCounter(121, "Honor", displayedHonor.ToString(), honorChangedAt);

            string bridgeStatus = "Bridge closed";
            if (saves.State.bridgeRepaired)
            {
                bridgeStatus = "Bridge open";
            }
            FramedPanel(new Rect(24, 170, 260, 91), PanelInk);
            GUI.Label(new Rect(34, 175, 244, 25), bridgeStatus + "   ·   Repairs "
                + saves.State.repairedBuildingIds.Count + "/" + GameRules.RepairableHouseCount, smallStyle);

            string power = "Power off";
            if (saves.State.powerRestored)
            {
                power = "Power on";
            }
            GUI.Label(new Rect(34, 201, 244, 25), power + "   ·   Parts " + ExpansionRules.Parts(saves.State) + "/3", smallStyle);
            string tools = "Axe needed";
            if (saves.State.ownsAxe)
            {
                tools = "Axe equipped";
            }
            GUI.Label(new Rect(34, 228, 244, 25), tools + "   ·   " + PlayTime(), smallStyle);

            if (Button(new Rect(845, 23, 157, 42), "Pause [M]"))
            {
                OpenPauseMenu();
            }
            DrawTownMap(new Rect(1022, 23, 234, 242));

            FramedPanel(new Rect(24, 582, 1232, 114), PanelInk);
            GUI.Label(new Rect(42, 593, 1190, 28), DemoObjective(), headingStyle);
            Target target = NearestTarget();
            GUI.Label(new Rect(42, 627, 1016, 29), target.Prompt, textStyle);
            if (!string.IsNullOrEmpty(target.Kind) && target.Prompt.StartsWith("[E]") && Button(new Rect(1080, 625, 156, 48), "Interact [E]", primaryButtonStyle))
            {
                Interact();
            }
            GUI.Label(new Rect(42, 663, 1000, 29), saves.Status, smallStyle);
        }

        private string DemoObjective()
        {
            return CurrentValleyObjective().Text;
        }

        private void UpdateHudValues()
        {
            SaveData state = saves.State;
            if (hudState != state)
            {
                hudState = state;
                coinsChangedAt = woodChangedAt = honorChangedAt = float.NegativeInfinity;
            }
            else
            {
                if (displayedCoins != state.coins)
                {
                    coinsChangedAt = Time.unscaledTime;
                }
                if (displayedWood != state.wood)
                {
                    woodChangedAt = Time.unscaledTime;
                }
                if (displayedHonor != state.honor)
                {
                    honorChangedAt = Time.unscaledTime;
                }
            }
            displayedCoins = state.coins;
            displayedWood = state.wood;
            displayedHonor = state.honor;
        }

        private void DrawHudCounter(float y, string caption, string value, float changedAt)
        {
            Rect row = new Rect(24, y, 260, 42);
            Color fill = PanelInk;
            if (Time.unscaledTime - changedAt < 1.05f)
            {
                fill = TimberBrown;
            }
            FramedPanel(row, fill);
            if (caption == "Wood")
            {
                Panel(new Rect(38, y + 15, 18, 12), TimberBrown);
                Panel(new Rect(52, y + 15, 8, 12), DustTan);
                Panel(new Rect(38, y + 14, 16, 3), DustTan);
                Panel(new Rect(54, y + 19, 3, 4), TimberBrown);
            }
            else if (caption == "Coins")
            {
                Panel(new Rect(40, y + 14, 17, 14), Amber);
                Panel(new Rect(44, y + 12, 9, 18), Amber);
                Panel(new Rect(47, y + 16, 3, 10), TimberBrown);
            }
            else
            {
                Panel(new Rect(45, y + 11, 7, 20), Amber);
                Panel(new Rect(39, y + 17, 19, 8), Amber);
            }
            GUI.Label(new Rect(70, y + 7, 100, 28), caption, counterStyle);
            GUI.Label(new Rect(170, y + 6, 97, 29), value, rightCounterStyle);
        }

        private void DrawWorldLabels()
        {
            foreach (BuildingDefinition house in WorldLayout.Buildings)
            {
                string label = house.Name + (!house.CanRepair ? " [LOCKED]"
                    : saves.State.repairedBuildingIds.Contains(house.Id) ? " [REPAIRED]" : " [" + house.WoodCost + " wood]");
                if (art == null)
                {
                    WorldLabel(new Vector3(house.X, 3.7f, house.Z), label);
                }
                else if (Distance(house.DoorX, house.DoorZ) < 4.6f)
                {
                    WorldLabel(new Vector3(house.X, .1f, house.Z - 1.4f) + sceneCamera.transform.up * 4.95f, label);
                }
            }
            string bridgeLabel = "BROKEN BRIDGE · Talk to Cal";
            if (saves.State.bridgeRepaired)
            {
                bridgeLabel = "BRIDGE OPEN";
            }
            WorldLabel(new Vector3(WorldLayout.BridgeX, 1.8f, (WorldLayout.RiverSouth + WorldLayout.RiverNorth) / 2f), bridgeLabel);
            WorldLabel(new Vector3(WorldLayout.MineX, 4.5f, WorldLayout.MineDoorZ + 3), "OLD MINE / LUCKY MINECART");
            DrawValleyLabels();
            foreach (TownspersonProfile person in TownDialogue.People)
            {
                if (person.Id == Townsperson.Eli || (person.Id == Townsperson.Mara && MaraIsInside))
                {
                    continue;
                }
                Vector3 spot = OutdoorSpot(person.Id);
                if (art != null && Distance(spot.x, spot.z) > 5f)
                {
                    continue;
                }
                WorldLabel(spot + sceneCamera.transform.up * 2.05f, person.Name);
            }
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
    }
}
