using UnityEngine;

namespace MiningTown
{
    public sealed partial class MiningTownPrototype
    {
        private Transform nora, inez;
        private GameObject beanVines;
        private bool residentDetailsOpen;

        private void BuildExpansionResidents()
        {
            nora = PlaceResident("Nora, gardener", new Vector3(13.3f, 0.05f, -30f),
                new Color(0.72f, 0.90f, 0.46f), ResidentPortrait.Nora);
            BuildingDefinition station = WorldLayout.FindBuilding("station");
            inez = PlaceResident("Inez, electrician", new Vector3(station.DoorX + 2.9f, 0.05f, station.DoorZ - 0.9f),
                new Color(0.75f, 0.67f, 0.96f), ResidentPortrait.Inez);

            Transform plot = Group("Community bean row").transform;
            plot.position = new Vector3(12.5f, 0, -33);
            Material soil = Colored(new Color(0.30f, 0.22f, 0.16f));
            Shape("Prepared soil", PrimitiveType.Cube, new Vector3(0, 0.06f, 0), new Vector3(2.1f, 0.1f, 4), soil, plot);
            beanVines = Group("Planted bean vines", plot);
            for (int i = 0; i < 4; i++)
            {
                float z = -1.45f + i * 0.94f;
                Shape("Bean pole", PrimitiveType.Cube, new Vector3(0, 0.5f, z), new Vector3(0.09f, 1, 0.09f), timber, plot);
                Shape("Bean leaves", PrimitiveType.Sphere, new Vector3(0.1f, 0.51f, z),
                    new Vector3(0.63f, 0.24f, 0.35f), foliage, beanVines.transform);
            }
        }

        private void ConsiderExpansionResidents(ref Target target, ref float best)
        {
            PickValleyTarget(ref target, ref best, nora.position.x, nora.position.z, "nora", "", "[E] Talk to Nora, the gardener");
            PickValleyTarget(ref target, ref best, inez.position.x, inez.position.z, "inez", "", "[E] Talk to Inez, the electrician");
        }

        private void TalkToExpansionResident(bool talkingToNora)
        {
            residentDetailsOpen = false;
            npcInteractionState = NpcInteractionState.TalkingToInez;
            if (talkingToNora)
            {
                npcInteractionState = NpcInteractionState.TalkingToNora;
            }
        }

        private void DrawExpansionResident(bool talkingToNora)
        {
            if (talkingToNora)
            {
                DrawNoraDialogue();
            }
            else
            {
                DrawInezDialogue();
            }

            if (Button(new Rect(776, 592, 242, 42), "See you later [Esc]"))
            {
                npcInteractionState = NpcInteractionState.Idle;
            }
        }

        private void DrawNoraDialogue()
        {
            SaveData state = saves.State;
            string line = ValleyDialogue.NoraGreeting;
            if (state.electedMayor)
            {
                line = ValleyDialogue.NoraElected;
            }
            else if (state.beansPlanted)
            {
                line = ValleyDialogue.NoraPlanted;
            }
            else if (state.gardenPromised && state.beanSeedsPurchased)
            {
                line = ValleyDialogue.NoraReady;
            }
            else if (state.gardenPromised)
            {
                line = ValleyDialogue.NoraWaiting;
            }
            if (residentDetailsOpen)
            {
                line = string.Format(ValleyDialogue.NoraVote, TownNpcRules.ElectionHonor);
            }

            DrawNpcDialoguePanel("SOUTH GARDEN", "Nora, gardener and town clerk", line, nora);
            if (residentDetailsOpen)
            {
                if (Button(new Rect(519, 592, 242, 42), "Back"))
                {
                    residentDetailsOpen = false;
                }
                return;
            }
            if (!state.gardenPromised)
            {
                DrawTownAction(262, "I’ll get the seeds", TownAction.AcceptGarden);
            }
            else if (state.beanSeedsPurchased && !state.beansPlanted)
            {
                DrawTownAction(262, "Plant the beans", TownAction.PlantSeeds);
            }
            if (state.powerRestored && !state.electedMayor)
            {
                DrawTownAction(519, "Stand for mayor", TownAction.HoldVote);
            }
            else if (!state.electedMayor && Button(new Rect(519, 592, 242, 42), "Ask about the town vote"))
            {
                residentDetailsOpen = true;
            }
        }

        private void DrawInezDialogue()
        {
            SaveData state = saves.State;
            string line = ValleyDialogue.InezGreeting;
            if (state.powerRestored)
            {
                line = ValleyDialogue.InezDone;
                if (residentDetailsOpen)
                {
                    line = ValleyDialogue.InezLetter;
                }
            }
            else if (residentDetailsOpen)
            {
                if (ExpansionRules.CanRestorePower(state, out line))
                {
                    line = "Everything is ready. We can close the switch.";
                }
            }

            DrawNpcDialoguePanel("NORTH POWER STATION", "Inez, electrician", line, inez);
            if (!state.powerRestored)
            {
                DrawTownAction(262, "Restore power", TownAction.RestorePower);
                if (state.powerRestored)
                {
                    residentDetailsOpen = false;
                }
            }
            string details = "Check the work order";
            if (state.powerRestored)
            {
                details = "Read the old letter";
            }
            if (residentDetailsOpen)
            {
                details = "Back";
            }
            if (Button(new Rect(519, 592, 242, 42), details))
            {
                residentDetailsOpen = !residentDetailsOpen;
            }
        }

        private void DrawTownAction(float x, string label, TownAction action)
        {
            GUI.enabled = TownNpcRules.CanChoose(action, saves.State, out _);
            if (Button(new Rect(x, 592, 242, 42), label))
            {
                if (action == TownAction.RestorePower)
                {
                    saves.RestorePower();
                }
                else
                {
                    saves.ChangeTown(action);
                }
            }
            GUI.enabled = true;
        }

        private void DrawGardenNotes()
        {
            SaveData state = saves.State;
            string garden = "Talk to Nora in the south garden.";
            if (state.beansPlanted)
            {
                garden = "The community bean row is planted.";
            }
            else if (state.beanSeedsPurchased)
            {
                garden = "Bring the seed packet to Nora.";
            }
            else if (state.gardenPromised)
            {
                garden = "Buy beans at Mara’s counter.";
            }

            FramedPanel(new Rect(915, 320, 340, 141), PanelInk);
            GUI.Label(new Rect(933, 333, 303, 28), "South garden", headingStyle);
            GUI.Label(new Rect(933, 367, 303, 55), garden, textStyle);
            string vote = "Vote opens when power is on.";
            if (state.electedMayor)
            {
                vote = "You were elected mayor.";
            }
            else if (state.powerRestored)
            {
                vote = "Town vote: " + state.honor + " / " + TownNpcRules.ElectionHonor + " Honor";
            }
            GUI.Label(new Rect(933, 425, 303, 26), vote, smallStyle);
        }

        private void DrawRestorationChecklist()
        {
            SaveData state = saves.State;
            FramedPanel(new Rect(25, 47, 340, 590), PanelInk);
            GUI.Label(new Rect(43, 60, 303, 30), "Restore the valley", headingStyle);
            float y = 100;
            DrawChecklistItem(ref y, "Clear the western trail", state.forestTrailCleared);
            DrawChecklistItem(ref y, "Recover the forester’s tools", ExpansionRules.Has(state, "tools"));
            DrawChecklistItem(ref y, "Repair the bridge with Cal", state.bridgeRepaired);
            DrawChecklistItem(ref y, "Get Eli’s supply map", state.minecartRounds > 0);
            int parts = ExpansionRules.Parts(state);
            DrawChecklistItem(ref y, "Find electrical parts (" + parts + "/3)", parts == 3);
            DrawChecklistItem(ref y, "Restore town power with Inez", state.powerRestored);
            GUI.Label(new Rect(43, y + 11, 303, 26), "Buildings repaired: " + state.repairedBuildingIds.Count
                + "/" + GameRules.RepairableHouseCount, headingStyle);
            y += 46;
            foreach (BuildingDefinition building in WorldLayout.Buildings)
                if (building.CanRepair)
                {
                    DrawChecklistItem(ref y, building.Name, ExpansionRules.Repaired(state, building.Id));
                }
        }

        private void DrawChecklistItem(ref float y, string label, bool complete)
        {
            string mark = "[  ] ";
            GUIStyle style = dimStyle;
            if (complete)
            {
                mark = "[x] ";
                style = restoredStyle;
            }
            GUI.Label(new Rect(43, y, 303, 26), mark + label, style);
            y += 27;
        }

        private void DrawResidentDirectory()
        {
            FramedPanel(new Rect(915, 47, 340, 255), PanelInk);
            GUI.Label(new Rect(933, 60, 303, 30), "Townspeople", headingStyle);
            string mara = "Mara · Workshop House entrance";
            if (MaraShopRepaired)
            {
                mara = "Mara · Inside Workshop House";
            }
            const string remainingResidents = "\nLena · Old Miner’s House\nRowan · Abandoned Ruins\nNora · South garden\nInez · North Power Station";
            GUI.Label(new Rect(933, 100, 303, 180),
                "Cal · South bridge approach\nEli · Arcade by the old mine\n" + mara + remainingResidents, textStyle);

            FramedPanel(new Rect(915, 480, 340, 107), PanelInk);
            GUI.Label(new Rect(933, 493, 303, 28), "Exploration", headingStyle);
            float minutes = Mathf.Floor(saves.State.activePlaySeconds / 60);
            int seconds = (int)(saves.State.activePlaySeconds % 60);
            GUI.Label(new Rect(933, 527, 303, 47),
                "Town memories: " + saves.State.inspectedLandmarkIds.Count + "/3\nActive play: "
                + minutes.ToString("0") + ":" + seconds.ToString("00"), smallStyle);
        }
    }
}
