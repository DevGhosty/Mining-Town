using System.Collections.Generic;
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

        // The order matches the columns of the townspeople sprite sheet.
        private enum ResidentPortrait { Cal, Mara, Eli, Nora, Inez }
        private readonly Sprite[,] residentFrames = new Sprite[5, 2];
        private readonly List<SpriteRenderer> residentRenderers = new List<SpriteRenderer>();
        private readonly List<ResidentPortrait> residentPortraits = new List<ResidentPortrait>();
        private Texture2D residentsAtlas;

        private bool ArcadeIsOpen => npcInteractionState == NpcInteractionState.PlayingArcade;

        private void PlaceArcadeMiner()
        {
            var position = new Vector3(WorldLayout.MineX - 1.5f, 0.05f, WorldLayout.MineDoorZ + 0.3f);
            arcadeMiner = PlaceResident("Eli, retired miner", position, new Color(0.95f, 0.77f, 0.59f), ResidentPortrait.Eli);
        }

        private Transform PlaceResident(string name, Vector3 position, Color fallbackTint, ResidentPortrait portrait)
        {
            if (residentsAtlas == null)
            {
                residentsAtlas = Resources.Load<Texture2D>("MiningTownNPC/Townspeople");
            }
            if (residentsAtlas == null || sceneCamera == null)
            {
                return PlaceTownNpc(name, position, fallbackTint);
            }

            int column = (int)portrait;
            if (residentFrames[column, 0] == null)
            {
                // Unity counts atlas rows from the bottom. The top row has open eyes.
                for (int frame = 0; frame < 2; frame++)
                    residentFrames[column, frame] = Sprite.Create(residentsAtlas,
                        new Rect(column * 32, (1 - frame) * 32, 32, 32), new Vector2(0.5f, 0.035f),
                        18f, 0, SpriteMeshType.FullRect);
            }

            Transform actor = Group(name).transform;
            actor.position = position;
            actor.rotation = sceneCamera.transform.rotation;
            SpriteRenderer renderer = actor.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = residentFrames[column, 0];
            residentRenderers.Add(renderer);
            residentPortraits.Add(portrait);
            return actor;
        }

        private void AnimateResidents()
        {
            for (int i = 0; i < residentRenderers.Count; i++)
            {
                SpriteRenderer renderer = residentRenderers[i];
                if (!renderer.gameObject.activeInHierarchy)
                {
                    continue;
                }
                int column = (int)residentPortraits[i];
                int frame = 0;
                if ((Time.unscaledTime + column * 0.53f) % 3.7f < 0.17f)
                {
                    frame = 1;
                }
                renderer.sprite = residentFrames[column, frame];
            }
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
            if (saves.State.minecartRounds > 0)
            {
                arcadeDialogueNode = ArcadeDialogue.Node.WelcomeBack;
            }
            npcInteractionState = NpcInteractionState.TalkingToMiner;
        }

        private void ChooseArcadeDialogue(ArcadeDialogue.Action choice)
        {
            if (npcInteractionState != NpcInteractionState.TalkingToMiner)
            {
                return;
            }

            switch (choice)
            {
                case ArcadeDialogue.Action.Greeting:
                    TalkToArcadeMiner();
                    break;
                case ArcadeDialogue.Action.Rules:
                    arcadeDialogueNode = ArcadeDialogue.Node.Rules;
                    break;
                case ArcadeDialogue.Action.Mine:
                    arcadeDialogueNode = ArcadeDialogue.Node.Mine;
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
            if (MinecartSpinning)
            {
                return;
            }
            TalkToArcadeMiner();
        }

        private void DrawArcadeDialogue()
        {
            ArcadeDialogue.Page page = ArcadeDialogue.Get(arcadeDialogueNode);
            DrawNpcDialoguePanel("MINING TOWN ARCADE", "Eli, retired miner", page.Line, arcadeMiner);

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

        private void DrawNpcDialoguePanel(string title, string speaker, string line, Transform actor)
        {
            ScreenShade(0.31f);
            FramedPanel(new Rect(230, 410, 820, 245), PanelInk);
            FramedPanel(new Rect(254, 437, 112, 128), Charcoal);
            SpriteRenderer renderer = actor.GetComponent<SpriteRenderer>();
            if (renderer != null && renderer.sprite != null)
            {
                Sprite portrait = renderer.sprite;
                Rect pixels = portrait.rect;
                Texture2D texture = portrait.texture;
                Rect uv = new Rect(pixels.x / texture.width, pixels.y / texture.height,
                    pixels.width / texture.width, pixels.height / texture.height);
                Color previous = GUI.color;
                GUI.color = renderer.color;
                GUI.DrawTextureWithTexCoords(new Rect(260, 452, 100, 100), texture, uv);
                GUI.color = previous;
            }

            GUI.Label(new Rect(388, 433, 633, 38), title, titleStyle);
            GUI.Label(new Rect(390, 478, 630, 27), speaker, headingStyle);
            GUI.Label(new Rect(390, 513, 620, 69), line, textStyle);
        }
    }
}
