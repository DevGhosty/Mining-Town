using UnityEngine;

namespace MiningTown
{
    public sealed partial class MiningTownPrototype
    {
        private void DrawNpcDialogue()
        {
            TownspersonProfile person = TownDialogue.Profile(conversation.Speaker);
            DialoguePage page = conversation.Page;
            Color accent = ResidentColors[(int)person.Id];
            ScreenShade(.24f);
            FramedPanel(new Rect(24,355,1232,346), PanelInk);
            Panel(new Rect(24,355,1232,4), accent);
            FramedPanel(new Rect(48,391,146,157), Charcoal);
            if (residentsAtlas != null)
            {
                float width = 1f / TownDialogue.People.Length;
                Rect portrait = art == null ? new Rect((int)person.Id * width, .5f, width, .5f)
                    : new Rect(((int)person.Id + .22f) * width, .68f, width * .56f, .29f);
                GUI.DrawTextureWithTexCoords(new Rect(55,399,132,142), residentsAtlas, portrait);
            }
            GUI.Label(new Rect(216,389,485,27), person.Role.ToUpperInvariant(), smallStyle);
            GUI.Label(new Rect(216,420,485,45), person.Name, titleStyle);
            GUI.Label(new Rect(216,477,495,150), TownNpcRules.Format(page.Speech, saves.State), textStyle);
            string reasonLine = "";
            for (int i = 0; i < page.Choices.Length; i++)
            {
                DialogueChoice choice = page.Choices[i];
                string reason;
                GUI.enabled = TownNpcRules.CanChoose(choice.Action, saves.State, out reason);
                if (!GUI.enabled && reasonLine.Length == 0)
                {
                    reasonLine = reason;
                }
                bool clicked = Button(new Rect(751,389 + i * 49,476,42),
                    (i + 1) + "   " + TownNpcRules.Format(choice.Label, saves.State));
                GUI.enabled = true;
                if (clicked) { SelectReply(i); return; }
            }
            GUI.Label(new Rect(751,591,476,54), reasonLine, smallStyle);
            string bag = saves.State.beanSeedsPurchased && !saves.State.beansPlanted ? "    Bean seeds x1" : "";
            GUI.Label(new Rect(48,648,678,30), "Wood  " + saves.State.wood + "    Coins  " + TownEconomy.Display(saves.State.coins) + "    Honor  " + saves.State.honor + (saves.State.ownsAxe ? "    Axe" : "") + bag, smallStyle);
            GUI.Label(new Rect(751,648,476,30), "Click a reply or press its number.    Esc to leave.", smallStyle);
        }

        private void DrawStore()
        {
            FramedPanel(new Rect(32, 28, 465, 82), PanelInk);
            GUI.Label(new Rect(50, 39, 430, 35), "Mara's General Store", titleStyle);
            GUI.Label(new Rect(50, 78, 430, 23), "Wallet   " + TownEconomy.PrizeLabel(saves.State.coins) + "     /     Wood " + saves.State.wood, smallStyle);
            WorldLabel(townspeople[(int)Townsperson.Mara].transform.position + sceneCamera.transform.up * 1.95f, "MARA  /  COUNTER");
            FramedPanel(new Rect(32,616,1216,74), PanelInk);
            string prompt = NearCounter ? "[E] Talk to Mara at the counter" : NearShopDoor
                ? "[E] Step outside" : "Walk up to the counter to speak to Mara.";
            GUI.Label(new Rect(53,633,655,42), prompt, headingStyle);
            if (NearCounter || NearShopDoor)
            {
                if (Button(new Rect(739, 631, 205, 42), "Interact [E]"))
                {
                    UseStore();
                    return;
                }
            }
            if (Button(new Rect(969, 631, 255, 42), "Back outside [Esc]"))
            {
                BackFromNpc();
            }
        }
    }
}
