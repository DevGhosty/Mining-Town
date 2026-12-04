using UnityEngine;

namespace MiningTown
{
    public sealed partial class MiningTownPrototype
    {
        private Transform lena;
        private BuildingDefinition lenaHouse;
        private LenaDialogue.Page lenaDialoguePage;

        private void PlaceLena()
        {
            lenaHouse = WorldLayout.FindBuilding("miner");
            // Keep Lena beside Main Street with separate space to interact at the door.
            var position = new Vector3(lenaHouse.DoorX - 2.35f, 0.05f, lenaHouse.DoorZ - 1.8f);
            lena = PlaceTownNpc("Lena, caretaker", position, new Color(1f, 0.72f, 0.88f));
        }

        private void TalkToLena()
        {
            lenaDialoguePage = LenaDialogue.Page.Greeting;
            npcInteractionState = NpcInteractionState.TalkingToLena;
        }

        private void DrawLenaDialogue()
        {
            string line = LenaDialogue.Greeting;
            bool repaired = saves.State.repairedBuildingIds.Contains(lenaHouse.Id);
            if (lenaDialoguePage == LenaDialogue.Page.History)
            {
                line = LenaDialogue.History;
            }
            else if (lenaDialoguePage == LenaDialogue.Page.Repairs)
            {
                line = string.Format(LenaDialogue.Repairs, lenaHouse.WoodCost, saves.State.wood);
                if (repaired)
                {
                    line = LenaDialogue.Repaired;
                }
            }

            DrawNpcDialoguePanel("MAIN STREET", "Lena, caretaker", line, lena);
            if (lenaDialoguePage == LenaDialogue.Page.Greeting)
            {
                if (Button(new Rect(262, 592, 242, 42), LenaDialogue.AskAboutRepairs))
                {
                    lenaDialoguePage = LenaDialogue.Page.Repairs;
                }
                if (Button(new Rect(519, 592, 242, 42), LenaDialogue.AskAboutTown))
                {
                    lenaDialoguePage = LenaDialogue.Page.History;
                }
            }
            else
            {
                if (lenaDialoguePage == LenaDialogue.Page.Repairs && !repaired)
                {
                    GUI.enabled = saves.State.wood >= lenaHouse.WoodCost;
                    if (Button(new Rect(262, 592, 242, 42), LenaDialogue.RepairHouse))
                    {
                        RepairHouseWithCue(lenaHouse.Id);
                    }
                    GUI.enabled = true;
                }
                if (Button(new Rect(519, 592, 242, 42), LenaDialogue.Back))
                {
                    lenaDialoguePage = LenaDialogue.Page.Greeting;
                }
            }

            if (Button(new Rect(776, 592, 242, 42), LenaDialogue.Leave))
            {
                npcInteractionState = NpcInteractionState.Idle;
            }
        }
    }
}
