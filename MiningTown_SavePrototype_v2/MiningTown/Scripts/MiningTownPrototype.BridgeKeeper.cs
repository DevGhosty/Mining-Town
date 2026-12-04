using UnityEngine;

namespace MiningTown
{
    public sealed partial class MiningTownPrototype
    {
        private Transform bridgeKeeper;
        private bool calWoodTipsOpen;

        private void PlaceBridgeKeeper()
        {
            // Stand beside the southern trail, clear of the bridge deck.
            var position = new Vector3(WorldLayout.BridgeX + 1.8f, 0.05f, WorldLayout.BridgeApproachZ - 2.2f);
            bridgeKeeper = PlaceResident("Bridge keeper", position, new Color(0.69f, 0.83f, 0.92f), ResidentPortrait.Cal);
        }

        private void TalkToBridgeKeeper()
        {
            calWoodTipsOpen = false;
            npcInteractionState = NpcInteractionState.TalkingToBridgeKeeper;
        }

        private void DrawBridgeKeeperDialogue()
        {
            bool repaired = saves.State.bridgeRepaired;
            string line = BridgeKeeperDialogue.Open;
            if (!repaired)
            {
                line = string.Format(BridgeKeeperDialogue.Broken, GameRules.BridgeWoodCost, saves.State.wood);
            }
            if (calWoodTipsOpen)
            {
                line = BridgeKeeperDialogue.WoodTips;
            }

            DrawNpcDialoguePanel("THE RIVER CROSSING", "Cal, bridge keeper", line, bridgeKeeper);
            if (!repaired && !calWoodTipsOpen)
            {
                GUI.enabled = saves.State.wood >= GameRules.BridgeWoodCost;
                if (Button(new Rect(262, 592, 242, 42), BridgeKeeperDialogue.Repair))
                {
                    saves.RepairBridge();
                    if (saves.State.bridgeRepaired)
                    {
                        PlayGameplayEffect(bridgeRepairCue);
                    }
                }
                GUI.enabled = true;
            }

            string tipsLabel = "Where can I find wood?";
            if (calWoodTipsOpen)
            {
                tipsLabel = "Back";
            }
            if (Button(new Rect(519, 592, 242, 42), tipsLabel))
            {
                calWoodTipsOpen = !calWoodTipsOpen;
            }
            if (Button(new Rect(776, 592, 242, 42), BridgeKeeperDialogue.Leave))
            {
                npcInteractionState = NpcInteractionState.Idle;
            }
        }
    }
}
