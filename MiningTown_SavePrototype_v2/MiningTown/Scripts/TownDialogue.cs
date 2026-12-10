using System;
using System.Collections.Generic;

namespace MiningTown
{
    public enum Townsperson { Cal, Mara, Eli, Nora, Inez }
    public enum TownAction
    {
        Read, Leave, RepairBridge, ReopenStore, EnterStore, Trade, BuyAxe, ClaimSeeds, AcceptGarden,
        PlantSeeds, PlayMinecart, RestorePower, HoldVote
    }

    public sealed class DialogueChoice
    {
        public readonly string Label, Next;
        public readonly TownAction Action;

        public DialogueChoice(string label, TownAction action, string next = null)
        {
            Label = label;
            Action = action;
            Next = next;
        }
    }

    public sealed class DialoguePage
    {
        public readonly string Key, Speech;
        public readonly DialogueChoice[] Choices;

        public DialoguePage(string key, string speech, params DialogueChoice[] choices)
        {
            Key = key;
            Speech = speech;
            Choices = choices;
        }
    }

    public sealed class TownspersonProfile
    {
        public readonly Townsperson Id;
        public readonly string Name, Role;
        public readonly Dictionary<string, DialoguePage> Pages = new Dictionary<string, DialoguePage>();

        public TownspersonProfile(Townsperson id, string name, string role, params DialoguePage[] pages)
        {
            Id = id;
            Name = name;
            Role = role;
            foreach (DialoguePage page in pages) Pages.Add(page.Key, page);
        }
    }

    public static class TownDialogue
    {
        private static DialogueChoice Ask(string label, string page)
        {
            return new DialogueChoice(label, TownAction.Read, page);
        }

        private static DialogueChoice Do(string label, TownAction action, string page = null)
        {
            return new DialogueChoice(label, action, page);
        }

        private static readonly DialogueChoice Back = Ask("Back", "@greeting");
        private static readonly DialogueChoice Bye = Do("Leave conversation", TownAction.Leave);

        public static readonly TownspersonProfile[] People =
        {
            new TownspersonProfile(Townsperson.Cal, "Cal", "Bridge keeper",
                new DialoguePage("broken", "See the white flood line on that post? We lost the middle span that night. I've got the bolts. Bring me {bridge} wood and we'll have a footbridge by supper.",
                    Do("Rebuild the span  /  {bridge} wood", TownAction.RepairBridge, "open"),
                    Ask("Who needs the bridge?", "crossing"), Ask("Where can I find wood?", "timber"), Bye),
                new DialoguePage("crossing", "Eli still walks down from the mine with his lunch tin. Some mornings we wave at each other across the water. I'd like to ask how he's doing without shouting.",
                    Back, Bye),
                new DialoguePage("timber", "Pick up fallen branches on Main Street or the south lanes. Each pile gives two wood. When you have an axe, look for the tall timber trees with pale paint on their trunks.",
                    Back, Bye),
                new DialoguePage("open", "Hear that? No creak. Go straight over, then step into the old mine landing. Eli's the one in the lamp hat. Ask him what he kept when the company pulled out.",
                    Ask("Is the old mine open?", "mine"), Bye),
                new DialoguePage("mine", "The landing is open. The deep shaft is fenced off, but Eli has three old ore carts waiting inside the first timber arch.",
                    Back, Bye)),

            new TownspersonProfile(Townsperson.Mara, "Mara", "General Store owner",
                new DialoguePage("shut", "I still have my mother's till key. What I don't have is a front that keeps the rain out. {store} wood would do the frame and the shutters.",
                    Do("Reopen the store  /  {store} wood", TownAction.ReopenStore, "opening"),
                    Ask("What's left to sell?", "shelves"), Bye),
                new DialoguePage("shelves", "There's a felling axe on the peg. I'll take {axe} coins for it when the store reopens. Eli still pays out the old town coins at the mine.",
                    Back, Bye),
                new DialoguePage("opening", "There. That door hasn't swung cleanly in years. Come inside and meet me at the counter.",
                    Do("Step inside", TownAction.EnterStore), Bye),
                new DialoguePage("counter", "The axe on that peg is for sale. The little seed envelope beside my ledger belongs to Nora. I promised to keep it here until someone came for it.",
                    Do("Trade with Mara", TownAction.Trade), Do("Pick up Nora's envelope", TownAction.ClaimSeeds, "sold"),
                    Ask("Tell me about the counter", "counterStory"), Bye),
                new DialoguePage("sold", "Nora's envelope is in your bag. She'll be at the garden. Anything else you need before you head out?",
                    Do("Trade with Mara", TownAction.Trade), Ask("Tell me about the counter", "counterStory"), Bye),
                new DialoguePage("growing", "Nora sent word the beans are in. I'm leaving the front shelf empty for the first basket.",
                    Do("Trade with Mara", TownAction.Trade), Ask("Tell me about the counter", "counterStory"), Bye),
                new DialoguePage("counterStory", "On payday the mine kept its books on one side of this counter. My mother kept credit for families on the other. I kept her book.",
                    Back, Bye)),

            new TownspersonProfile(Townsperson.Eli, "Eli", "Retired miner",
                new DialoguePage("hello", "Pull up a crate. These carts got us through plenty of wet lunch breaks. Set down {entry} wood, pick a cart and see what it pays. Mara still takes these coins.",
                    Do("Play Lucky Minecart", TownAction.PlayMinecart), Ask("Teach me the rules", "rules"),
                    Ask("What is down the shaft?", "shaft"), Bye),
                new DialoguePage("rules", "The carts hide 1, 2 and 3 coins. Bank your prize or spin to double it. The first spin has an 80% chance. Each win takes off ten percentage points, down to 10%. Bust and the cart is empty.",
                    Do("Go to the carts", TownAction.PlayMinecart), Back, Bye),
                new DialoguePage("shaft", "Stay on the timbered landing. We sealed the lower shaft after the last shift. The spare electrical parts are above ground. Finish any round and I'll mark them on your map.",
                    Back, Bye),
                new DialoguePage("mapped", "The pencil marks are mine. The coil is northwest, the fuse box up on the ridge, and the switch gear northeast. Get the railway depot working so you can haul them.",
                    Do("Play another round", TownAction.PlayMinecart), Ask("Remind me of the rules", "rules"), Bye),
                new DialoguePage("held", "I kept your cart right here. It costs nothing to finish a round you've already started. Bank what's in it, or give the wheel another turn.",
                    Do("Resume my cart", TownAction.PlayMinecart), Ask("Remind me of the rules", "rules"), Bye)),

            new TownspersonProfile(Townsperson.Nora, "Nora", "Gardener & town clerk",
                new DialoguePage("ask", "My dad left a garden fork by the last family plot. I've kept the weeds down, but I haven't a single bean to sow. Could you get the old seed packet from Mara?",
                    Do("I'll get the seeds", TownAction.AcceptGarden, "accepted"),
                    Ask("Where is Mara's store?", "directions"), Ask("Ask about the town vote", "vote"), Bye),
                new DialoguePage("accepted", "I'll meet you at the south garden. Look for the empty bean poles beside the rows. Bring me Mara's packet and we'll put the first crop in together.",
                    Ask("Where is the store?", "directions"), Ask("Ask about the town vote", "vote"), Bye),
                new DialoguePage("waiting", "The poles are in. Have you got Mara's seed packet? If the shop's still boarded up, help her fix the shutters first.",
                    Do("Plant the packet together", TownAction.PlantSeeds, "planted"),
                    Ask("Where is the store?", "directions"), Ask("Ask about the town vote", "vote"), Bye),
                new DialoguePage("directions", "Take the road south from Main Street. The General Store is just west of it. Once it's repaired, go in the front door and speak to Mara at the counter.",
                    Back, Bye),
                new DialoguePage("planted", "There, two beans to a pole. In September the children can pick the bottom ones and I'll bring a stool for the rest. That's a harvest worth staying for.",
                    Ask("Ask about the town vote", "vote"), Bye),
                new DialoguePage("vote", "The town charter is still in my ledger. With {vote} Honor, the residents will back a new mayor. If you want the job, I'll call the vote here.",
                    Do("Call the election", TownAction.HoldVote, "elected"), Back, Bye),
                new DialoguePage("elected", "Five hands went up before I finished reading your name. It's in the ledger now, Mayor. When the company writes again, they'll have to address this town by name.",
                    Back, Bye)),

            new TownspersonProfile(Townsperson.Inez, "Inez", "Town electrician",
                new DialoguePage("dark", "I used to kill this circuit at the end of every shift. Today we get to do the opposite. Help me check the parts and the buildings, then we'll close the switch together.",
                    Ask("Read the work order", "work"), Do("Reconnect the town", TownAction.RestorePower, "lit"),
                    Ask("Who owns the line?", "line"), Bye),
                new DialoguePage("work", "{workOrder}",
                    Do("Close the switch  /  {power} wood", TownAction.RestorePower, "lit"), Back, Bye),
                new DialoguePage("line", "See the brass tags? Every house has a name stamped on it. The company only bothered to number the shafts. I kept the names when I redrew the circuit.",
                    Back, Bye),
                new DialoguePage("lit", "Look down the hill. Kitchen windows, all the way to the bridge. I've waited years to see those lamps without a shift whistle blowing.",
                    Ask("What's in that envelope?", "letter"), Bye),
                new DialoguePage("letter", "Postmarked yesterday. The old company wants us to mark out its right of way. I put it in Nora's town ledger. This time everybody gets to read the fine print.",
                    Back, Bye))
        };

        public static TownspersonProfile Profile(Townsperson id) { return People[(int)id]; }
    }
}
