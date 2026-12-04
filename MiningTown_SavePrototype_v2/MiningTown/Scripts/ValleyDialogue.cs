namespace MiningTown
{
    public enum TownAction
    {
        BuySeeds, AcceptGarden, PlantSeeds, RestorePower, HoldVote
    }

    internal static class ValleyDialogue
    {
        internal const string NoraGreeting = "I’ve been keeping the beds clear, but I have nothing to plant. Could you bring Mara’s last packet of bean seeds?";
        internal const string NoraWaiting = "Mara has the seeds at her shop counter. Bring them to me here in the south garden.";
        internal const string NoraReady = "You found the beans. Let’s plant them by the old poles.";
        internal const string NoraPlanted = "Two beans to a pole. If they take, Mara will have something local to put in her shop window again.";
        internal const string NoraElected = "It’s in the ledger now, Mayor. You can keep exploring and fixing up the valley.";
        internal const string NoraVote = "Once Inez gets the power back on, we can hold a vote. You’ll need {0} Honor before I can put your name down.";
        internal const string InezGreeting = "Help me get the old circuit working. Check the work order for the parts and repairs we need.";
        internal const string InezDone = "Look down the hill. Kitchen windows, all the way to the bridge. I’ve waited years to see those lamps again.";
        internal const string InezLetter = "The last station crew left a note in the switch box: ‘When the lights come back, leave the porch lamps on so we can see them from the ridge.’";
        internal const string MaraSeeds = "I’ve got one packet of runner beans left. You can trade {0} wood for it. Bring it to Nora in the south garden.";
        internal const string MaraSold = "That was the last packet. Nora can show you where to plant it.";
        internal const string MaraPlanted = "Nora tells me the beans are in. I’m leaving a shelf clear for the first basket.";
    }
}
