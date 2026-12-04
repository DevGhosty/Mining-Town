namespace MiningTown
{
    internal static class ArcadeDialogue
    {
        internal enum Node { Greeting, Rules, WelcomeBack, Mine }
        internal enum Action { Greeting, Rules, Play, Leave, Mine }

        internal readonly struct Choice
        {
            internal readonly string Label;
            internal readonly Action Next;

            internal Choice(string label, Action next)
            {
                Label = label;
                Next = next;
            }
        }

        internal readonly struct Page
        {
            internal readonly string Line;
            internal readonly Choice[] Choices;

            internal Page(string line, params Choice[] choices)
            {
                Line = line;
                Choices = choices;
            }
        }

        private static readonly Page Greeting = new Page(
            "I’m Eli. I kept a few carts after the mine closed. Finish a round of Lucky Minecart and I’ll share my electrical supply map.",
            new Choice("Play Lucky Minecart", Action.Play),
            new Choice("How does it work?", Action.Rules),
            new Choice("Maybe later [Esc]", Action.Leave));

        private static readonly Page Rules = new Page(
            "Pick a cart, then bank its prize or spin to double it. Your first spin has an 80% chance. Each win lowers the odds. A bust loses this round's points.",
            new Choice("Play Lucky Minecart", Action.Play),
            new Choice("Back", Action.Greeting),
            new Choice("Why did the mine close?", Action.Mine));

        private static readonly Page WelcomeBack = new Page(
            "My supply map is yours. Check the northern caches after reopening the Railway Depot. Up for another round?",
            new Choice("Back to Lucky Minecart", Action.Play),
            new Choice("How does it work?", Action.Rules),
            new Choice("See you later [Esc]", Action.Leave));

        private static readonly Page Mine = new Page(
            "The lower shaft flooded after the river rose. We got everyone out, but it wasn’t safe to send crews back. These carts are about all I kept.",
            new Choice("Play Lucky Minecart", Action.Play),
            new Choice("Back", Action.Greeting),
            new Choice("See you later [Esc]", Action.Leave));

        internal static Page Get(Node node)
        {
            switch (node)
            {
                case Node.Rules: return Rules;
                case Node.WelcomeBack: return WelcomeBack;
                case Node.Mine: return Mine;
                default: return Greeting;
            }
        }
    }
}
