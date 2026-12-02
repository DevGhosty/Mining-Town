namespace MiningTown
{
    internal static class LenaDialogue
    {
        internal enum Page { Greeting, Repairs, History }

        internal const string Greeting = "I'm Lena. I look after the houses people left behind. Did you need a hand finding your way?";
        internal const string Repairs = "The Old Miner's House needs {0} wood. You have {1}. Gather some from the bundles along Main Street, then bring it here.";
        internal const string Repaired = "The Old Miner's House is standing again. Thank you. If you're heading north, look for Cal by the river crossing.";
        internal const string History = "When the mine shut down, families left on the last supply trains. A few of us stayed. I still have the keys to some of their houses.";
        internal const string AskAboutRepairs = "How can I help?";
        internal const string AskAboutTown = "What happened here?";
        internal const string RepairHouse = "Repair house";
        internal const string Back = "Back";
        internal const string Leave = "See you later [Esc]";
    }
}
