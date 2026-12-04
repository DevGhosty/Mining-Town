namespace MiningTown
{
    // All durable NPC state is stored in SaveData. The ledger includes exactly one seed purchase.
    public static class TownNpcRules
    {
        public const int SeedPrice = 2;
        public const int GardenHonor = 10;
        public const int ElectionHonor = 100;

        public static bool CanChoose(TownAction action, SaveData state, out string reason)
        {
            reason = "";
            switch (action)
            {
                case TownAction.BuySeeds:
                    if (!ExpansionRules.Repaired(state, "workshop"))
                    {
                        reason = "The store is still boarded up.";
                    }
                    else if (state.beanSeedsPurchased)
                    {
                        reason = "Mara's seed packet has already been sold.";
                    }
                    else if (state.wood < SeedPrice)
                    {
                        reason = "A packet costs " + SeedPrice + " wood.";
                    }
                    break;
                case TownAction.AcceptGarden:
                    if (state.gardenPromised)
                    {
                        reason = "You already agreed to help Nora.";
                    }
                    break;
                case TownAction.PlantSeeds:
                    if (!state.gardenPromised)
                    {
                        reason = "Speak to Nora about the old plot.";
                    }
                    else if (state.beansPlanted)
                    {
                        reason = "The beans are already planted.";
                    }
                    else if (!state.beanSeedsPurchased)
                    {
                        reason = "Bring the bean seeds from Mara's counter.";
                    }
                    break;
                case TownAction.RestorePower:
                    return ExpansionRules.CanRestorePower(state, out reason);
                case TownAction.HoldVote:
                    if (state.electedMayor)
                    {
                        reason = "The town already elected you.";
                    }
                    else if (!state.powerRestored)
                    {
                        reason = "Restore town power before calling the vote.";
                    }
                    else if (state.honor < ElectionHonor)
                    {
                        reason = "The vote needs " + ElectionHonor + " Honor.";
                    }
                    break;
            }
            return reason.Length == 0;
        }

        public static bool TryChangeTown(TownAction action, SaveData state, out string message)
        {
            if (!CanChoose(action, state, out message))
            {
                return false;
            }
            switch (action)
            {
                case TownAction.AcceptGarden:
                    state.gardenPromised = true;
                    message = "Bring Mara’s seeds back to Nora in the south garden.";
                    return true;
                case TownAction.BuySeeds:
                    state.wood -= SeedPrice;
                    state.beanSeedsPurchased = true;
                    message = "One packet of runner beans added to your bag.";
                    return true;
                case TownAction.PlantSeeds:
                    state.beansPlanted = true;
                    state.honor += GardenHonor;
                    message = "Community bean row planted. +" + GardenHonor + " Honor.";
                    return true;
                case TownAction.HoldVote:
                    state.electedMayor = true;
                    message = "The residents elected you mayor. You can keep exploring and restoring the valley.";
                    return true;
                default:
                    message = "That choice changes no town record.";
                    return false;
            }
        }

        public static bool Validate(SaveData state, out string error)
        {
            error = null;
            if (state.beanSeedsPurchased && !ExpansionRules.Repaired(state, "workshop"))
            {
                error = "The seed sale requires an open store.";
            }
            else if (state.beansPlanted && (!state.gardenPromised || !state.beanSeedsPurchased))
            {
                error = "The bean row needs Nora's request and a purchased packet.";
            }
            else if (state.electedMayor && state.honor < ElectionHonor)
            {
                error = "The town vote requires sufficient Honor.";
            }
            return error == null;
        }

    }
}
