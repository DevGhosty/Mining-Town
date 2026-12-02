namespace MiningTown
{
    public enum RuinsSurveyProgress
    {
        NotStarted, Looking, MarkerFound, Reported
    }

    internal static class RowanDialogue
    {
        internal const string Greeting = "I'm Rowan. There should be an old survey marker on the front wall of these ruins. Could you take a look while I finish sketching the trail?";
        internal const string Looking = "Check the front of the ruins, just off the trail. The survey marker should be low on the wall.";
        internal const string Marker = "You find a brass marker stamped with a pine tree. Show Rowan what you found.";
        internal const string Found = "A pine tree on a brass marker? That's the old survey mark. I can use it to line up my sketch with the town's old maps.";
        internal const string Reported = "I've marked the ruins on my sketch. The old plans call this the weigh house. Every cart from the mine once stopped here.";
        internal const string Reward = "Survey complete. +{0} Honor.";
        internal const string Accept = "I'll look for it";
        internal const string Report = "Report the marker";
        internal const string Leave = "See you later [Esc]";
    }
}
