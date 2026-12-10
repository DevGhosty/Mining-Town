using System;

namespace MiningTown
{
    public enum NpcMode
    {
        Exploring, OutdoorDialogue, InsideStore, CounterDialogue, ShopStock,
        InsideMine, MineDialogue, PlayingMinecart, Election
    }

    public sealed class TownNpcSession
    {
        public NpcMode Mode { get; private set; }
        public Townsperson Speaker { get; private set; }
        public string PageKey { get; private set; }
        private bool noraMetAtHouse;

        public bool InStore => Mode == NpcMode.InsideStore || Mode == NpcMode.CounterDialogue || Mode == NpcMode.ShopStock;
        public bool InMine => Mode == NpcMode.InsideMine || Mode == NpcMode.MineDialogue || Mode == NpcMode.PlayingMinecart;
        public bool Indoors => InStore || InMine;
        public bool Talking => Mode == NpcMode.OutdoorDialogue || Mode == NpcMode.CounterDialogue || Mode == NpcMode.MineDialogue;
        public bool NoraStillAtHouse => Talking && Speaker == Townsperson.Nora && noraMetAtHouse;
        public DialoguePage Page => TownDialogue.Profile(Speaker).Pages[PageKey];

        public void Reset()
        {
            Mode = NpcMode.Exploring;
            noraMetAtHouse = false;
            PageKey = null;
        }

        public bool StartTalking(Townsperson person, SaveData s)
        {
            bool atCounter = Mode == NpcMode.InsideStore && person == Townsperson.Mara;
            bool atCarts = Mode == NpcMode.InsideMine && person == Townsperson.Eli;
            if (!atCounter && !atCarts && Mode != NpcMode.Exploring)
            {
                return false;
            }
            if (person == Townsperson.Eli && (!atCarts || !s.bridgeRepaired))
            {
                return false;
            }
            if (person == Townsperson.Mara && atCounter != ExpansionRules.Repaired(s, "store"))
            {
                return false;
            }
            Speaker = person;
            noraMetAtHouse = person == Townsperson.Nora && !s.gardenPromised;
            Mode = atCounter ? NpcMode.CounterDialogue : atCarts ? NpcMode.MineDialogue : NpcMode.OutdoorDialogue;
            PageKey = TownNpcRules.Greeting(person, s, atCounter);
            return true;
        }

        public bool EnterStore(SaveData s)
        {
            if (Mode != NpcMode.Exploring && !(Mode == NpcMode.OutdoorDialogue && Speaker == Townsperson.Mara))
            {
                return false;
            }
            if (!ExpansionRules.Repaired(s, "store"))
            {
                return false;
            }
            Mode = NpcMode.InsideStore;
            PageKey = null;
            return true;
        }

        public bool EnterMine(SaveData s)
        {
            if (Mode != NpcMode.Exploring || !s.bridgeRepaired)
            {
                return false;
            }
            Mode = NpcMode.InsideMine;
            PageKey = null;
            return true;
        }

        public void BackOut(SaveData s)
        {
            switch (Mode)
            {
                case NpcMode.PlayingMinecart:
                    Mode = NpcMode.MineDialogue;
                    PageKey = TownNpcRules.Greeting(Townsperson.Eli, s, false);
                    break;
                case NpcMode.MineDialogue: Mode = NpcMode.InsideMine; PageKey = null; break;
                case NpcMode.ShopStock:
                    Mode = NpcMode.CounterDialogue;
                    PageKey = TownNpcRules.Greeting(Townsperson.Mara, s, true);
                    break;
                case NpcMode.CounterDialogue: Mode = NpcMode.InsideStore; PageKey = null; break;
                case NpcMode.Election: Mode = NpcMode.OutdoorDialogue; PageKey = "elected"; break;
                default: Reset(); break;
            }
        }

        public bool Choose(int index, SaveData s, Func<TownAction, bool> changeTown)
        {
            if (!Talking || index < 0 || index >= Page.Choices.Length)
            {
                return false;
            }
            DialogueChoice choice = Page.Choices[index];
            if (!TownNpcRules.CanChoose(choice.Action, s, out string reason))
            {
                return false;
            }
            switch (choice.Action)
            {
                case TownAction.Leave: BackOut(s); return true;
                case TownAction.EnterStore: return EnterStore(s);
                case TownAction.Trade:
                    if (Mode != NpcMode.CounterDialogue || Speaker != Townsperson.Mara)
                    {
                        return false;
                    }
                    Mode = NpcMode.ShopStock; PageKey = null; return true;
                case TownAction.PlayMinecart:
                    if (Mode != NpcMode.MineDialogue || Speaker != Townsperson.Eli)
                    {
                        return false;
                    }
                    Mode = NpcMode.PlayingMinecart; PageKey = null; return true;
                case TownAction.HoldVote:
                    if (Speaker != Townsperson.Nora || !changeTown(choice.Action))
                    {
                        return false;
                    }
                    Mode = NpcMode.Election; PageKey = null; return true;
                case TownAction.Read: break;
                default:
                    if (!changeTown(choice.Action))
                    {
                        return false;
                    }
                    break;
            }
            PageKey = choice.Next;
            if (PageKey == "@greeting")
            {
                PageKey = NoraStillAtHouse && s.gardenPromised ? "accepted" : TownNpcRules.Greeting(Speaker, s, InStore);
            }
            if (Speaker == Townsperson.Nora && PageKey == "vote" && s.electedMayor)
            {
                PageKey = "elected";
            }
            return true;
        }
    }
}
