using UnityEngine;

namespace MiningTown
{
    public sealed partial class MiningTownPrototype
    {
        private enum NpcInteractionState
        {
            Idle, TalkingToMiner, TalkingToBridgeKeeper, PlayingArcade,
            TalkingToMaraOutside, InMaraShop, TalkingToMaraInside, TalkingToLena, TalkingToRowan, TalkingToNora, TalkingToInez
        }

        private NpcInteractionState npcInteractionState;
        private ArcadeDialogue.Node arcadeDialogueNode;
        private Transform arcadeMiner;

        private bool ArcadeIsOpen => npcInteractionState == NpcInteractionState.PlayingArcade;

        private void PlaceArcadeMiner()
        {
            var position = new Vector3(WorldLayout.MineX - 1.5f, 0.05f, WorldLayout.MineDoorZ + 0.3f);
            arcadeMiner = PlaceTownNpc("Eli, retired miner", position, new Color(0.95f, 0.77f, 0.59f));
        }

        private Transform PlaceTownNpc(string name, Vector3 position, Color tint)
        {
            Transform npc = Group(name).transform;
            npc.position = position;

            Sprite sprite = explorerFrames[0, 0];
            if (sprite != null && sceneCamera != null)
            {
                npc.rotation = sceneCamera.transform.rotation;
                var renderer = npc.gameObject.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.color = tint;
                return npc;
            }

            Shape("Miner coat", PrimitiveType.Capsule, new Vector3(0, 0.7f, 0),
                new Vector3(0.55f, 0.65f, 0.55f), Colored(tint * new Color(0.55f, 0.34f, 0.22f)), npc);
            Shape("Miner cap", PrimitiveType.Sphere, new Vector3(0, 1.3f, 0),
                new Vector3(0.66f, 0.29f, 0.66f), Colored(new Color(0.87f, 0.60f, 0.25f)), npc);
            return npc;
        }

        private void TalkToArcadeMiner()
        {
            arcadeDialogueNode = ArcadeDialogue.Node.Greeting;
            npcInteractionState = NpcInteractionState.TalkingToMiner;
        }

        private void ChooseArcadeDialogue(ArcadeDialogue.Action choice)
        {
            if (npcInteractionState != NpcInteractionState.TalkingToMiner) return;

            switch (choice)
            {
                case ArcadeDialogue.Action.Greeting:
                    arcadeDialogueNode = ArcadeDialogue.Node.Greeting;
                    break;
                case ArcadeDialogue.Action.Rules:
                    arcadeDialogueNode = ArcadeDialogue.Node.Rules;
                    break;
                case ArcadeDialogue.Action.Play:
                    OpenMinecart();
                    npcInteractionState = NpcInteractionState.PlayingArcade;
                    break;
                case ArcadeDialogue.Action.Leave:
                    npcInteractionState = NpcInteractionState.Idle;
                    break;
            }
        }

        private void ReturnToArcadeMiner()
        {
            if (MinecartSpinning) return;
            arcadeDialogueNode = ArcadeDialogue.Node.WelcomeBack;
            npcInteractionState = NpcInteractionState.TalkingToMiner;
        }

        private void DrawArcadeDialogue()
        {
            ArcadeDialogue.Page page = ArcadeDialogue.Get(arcadeDialogueNode);
            DrawNpcDialoguePanel("MINING TOWN ARCADE", "Eli, retired miner", page.Line);

            for (int i = 0; i < page.Choices.Length; i++)
            {
                ArcadeDialogue.Choice choice = page.Choices[i];
                if (Button(new Rect(262 + i * 257, 592, 242, 42), choice.Label))
                {
                    ChooseArcadeDialogue(choice.Next);
                    return;
                }
            }
        }

        private void DrawNpcDialoguePanel(string title, string speaker, string line)
        {
            Panel(new Rect(0, 0, 1280, 720), new Color(0, 0, 0, 0.35f));
            Panel(new Rect(230, 410, 820, 245), new Color(0.07f, 0.13f, 0.15f, 0.98f));
            GUI.Label(new Rect(262, 432, 760, 42), title, titleStyle);
            GUI.Label(new Rect(262, 477, 760, 27), speaker, headingStyle);
            GUI.Label(new Rect(262, 510, 740, 65), line, textStyle);
        }
    }
}
