using UnityEngine;

namespace MiningTown
{
    public sealed partial class MiningTownPrototype
    {
        private Transform rowan;

        private void PlaceRowan()
        {
            BuildingDefinition ruins = WorldLayout.FindBuilding("ruins");
            // Stand on the east shoulder of the trail, clear of the ruins entrance.
            var position = new Vector3(ruins.DoorX + 3.6f, 0.05f, ruins.DoorZ - 0.7f);
            rowan = PlaceTownNpc("Rowan, surveyor", position, new Color(0.71f, 0.94f, 0.64f));
        }

        private void DrawRowanDialogue()
        {
            RuinsSurveyProgress progress = saves.State.ruinsSurvey;
            string line = RowanDialogue.Greeting;
            switch (progress)
            {
                case RuinsSurveyProgress.Looking: line = RowanDialogue.Looking; break;
                case RuinsSurveyProgress.MarkerFound: line = RowanDialogue.Found; break;
                case RuinsSurveyProgress.Reported: line = RowanDialogue.Reported; break;
            }

            DrawNpcDialoguePanel("ABANDONED RUINS", "Rowan, surveyor", line, rowan);
            if (progress == RuinsSurveyProgress.NotStarted)
            {
                if (Button(new Rect(262, 592, 242, 42), RowanDialogue.Accept))
                {
                    saves.StartRuinsSurvey();
                }
            }
            else if (progress == RuinsSurveyProgress.MarkerFound)
            {
                if (Button(new Rect(262, 592, 242, 42), RowanDialogue.Report))
                {
                    saves.ReportRuinsMarker();
                }
            }
            if (Button(new Rect(519, 592, 242, 42), RowanDialogue.Leave))
            {
                npcInteractionState = NpcInteractionState.Idle;
            }
        }
    }
}
