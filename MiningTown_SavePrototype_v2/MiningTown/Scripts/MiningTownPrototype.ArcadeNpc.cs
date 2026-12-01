using UnityEngine;

namespace MiningTown
{
    public sealed partial class MiningTownPrototype
    {
        private enum ArcadeNpcState { Idle, Talking, PlayingArcade }

        private ArcadeNpcState arcadeNpcState;
        private ArcadeDialogue.Node arcadeDialogueNode;
        private Transform arcadeMiner;

        private bool ArcadeIsOpen => arcadeNpcState == ArcadeNpcState.PlayingArcade;

        private void PlaceArcadeMiner()
        {
            arcadeMiner = Group("Retired miner").transform;
            arcadeMiner.position = new Vector3(WorldLayout.MineX - 1.5f, 0.05f, WorldLayout.MineDoorZ + 0.3f);

            Sprite sprite = explorerFrames[0, 0];
            if (sprite != null && sceneCamera != null)
            {
                arcadeMiner.rotation = sceneCamera.transform.rotation;
                var renderer = arcadeMiner.gameObject.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.color = new Color(0.95f, 0.77f, 0.59f);
                return;
            }

            Shape("Miner coat", PrimitiveType.Capsule, new Vector3(0, 0.7f, 0),
                new Vector3(0.55f, 0.65f, 0.55f), Colored(new Color(0.55f, 0.34f, 0.22f)), arcadeMiner);
            Shape("Miner cap", PrimitiveType.Sphere, new Vector3(0, 1.3f, 0),
                new Vector3(0.66f, 0.29f, 0.66f), Colored(new Color(0.87f, 0.60f, 0.25f)), arcadeMiner);
        }

        private void TalkToArcadeMiner()
        {
            arcadeDialogueNode = ArcadeDialogue.Node.Greeting;
            arcadeNpcState = ArcadeNpcState.Talking;
        }

        private void ChooseArcadeDialogue(ArcadeDialogue.Action choice)
        {
            if (arcadeNpcState != ArcadeNpcState.Talking) return;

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
                    arcadeNpcState = ArcadeNpcState.PlayingArcade;
                    break;
                case ArcadeDialogue.Action.Leave:
                    arcadeNpcState = ArcadeNpcState.Idle;
                    break;
            }
        }

        private void ReturnToArcadeMiner()
        {
            if (MinecartSpinning) return;
            arcadeDialogueNode = ArcadeDialogue.Node.WelcomeBack;
            arcadeNpcState = ArcadeNpcState.Talking;
        }

        private void DrawArcadeDialogue()
        {
            ArcadeDialogue.Page page = ArcadeDialogue.Get(arcadeDialogueNode);
            Panel(new Rect(0, 0, 1280, 720), new Color(0, 0, 0, 0.35f));
            Panel(new Rect(230, 410, 820, 245), new Color(0.07f, 0.13f, 0.15f, 0.98f));
            GUI.Label(new Rect(262, 432, 760, 42), "MINING TOWN ARCADE", titleStyle);
            GUI.Label(new Rect(262, 477, 760, 27), "Retired miner", headingStyle);
            GUI.Label(new Rect(262, 510, 740, 65), page.Line, textStyle);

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
    }
}
