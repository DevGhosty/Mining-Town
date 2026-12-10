namespace MiningTown
{
    public static class TownNpcRules
    {
        public const int GardenHonor = 10;
        public const int ElectionHonor = 200;

        public static bool CanChoose(TownAction action, SaveData state, out string reason)
        {
            reason = "";
            switch (action)
            {
                case TownAction.RepairBridge:
                    return GameRules.CanRepairBridge(state, out reason);
                case TownAction.ReopenStore:
                    return GameRules.CanRepairBuilding(state, "store", out reason);
                case TownAction.EnterStore:
                    if (!ExpansionRules.Repaired(state, "store"))
                    {
                        reason = "Reopen the store first.";
                    }
                    break;
                case TownAction.ClaimSeeds:
                    if (!ExpansionRules.Repaired(state, "store"))
                    {
                        reason = "The store is still boarded up.";
                    }
                    else if (state.beanSeedsPurchased)
                    {
                        reason = "You have already collected Nora's envelope.";
                    }
                    else if (!state.gardenPromised)
                    {
                        reason = "Ask Nora about her garden first.";
                    }
                    break;
                case TownAction.BuyAxe:
                    return TownEconomy.CanBuyAxe(state, out reason);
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
                case TownAction.PlayMinecart:
                    if (!state.bridgeRepaired)
                    {
                        reason = "Repair the bridge to meet Eli.";
                    }
                    break;
                case TownAction.RestorePower:
                    return ExpansionRules.CanRestorePower(state, out reason);
                case TownAction.HoldVote:
                    if (state.electedMayor)
                    {
                        reason = "The town already elected you.";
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
                    message = "Nora will meet you at the south garden.";
                    return true;
                case TownAction.ClaimSeeds:
                    state.beanSeedsPurchased = true;
                    message = "Mara hands you Nora's seed envelope.";
                    return true;
                case TownAction.PlantSeeds:
                    state.beansPlanted = true;
                    state.honor += GardenHonor;
                    message = "Community bean row planted. +" + GardenHonor + " Honor.";
                    return true;
                case TownAction.BuyAxe:
                    return TownEconomy.TryBuyAxe(state, out message);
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
            if ((state.legacyMayor && !state.electedMayor) || (state.legacySeedTrade && !state.beanSeedsPurchased) || (state.legacyWorkshopStore && !ExpansionRules.Repaired(state, "workshop")))
            {
                error = "Invalid legacy town record.";
            }
            else if (state.beanSeedsPurchased && !ExpansionRules.Repaired(state, "store") && !(state.legacyWorkshopStore && state.legacySeedTrade))
            {
                error = "The seed envelope requires an open store.";
            }
            else if (state.beansPlanted && (!state.gardenPromised || !state.beanSeedsPurchased))
            {
                error = "The bean row needs Nora's request and a seed packet.";
            }
            else if (state.electedMayor && state.honor < (state.legacyMayor ? 100 : ElectionHonor))
            {
                error = "The town vote requires sufficient Honor.";
            }
            return error == null;
        }

        public static string GardenTask(SaveData s)
        {
            if (s.beansPlanted)
            {
                return "Bean row planted";
            }
            if (!s.gardenPromised)
            {
                return "Meet Nora by the old miner's house";
            }
            if (s.beanSeedsPurchased)
            {
                return "Bring the seeds to Nora in the south garden";
            }
            if (!ExpansionRules.Repaired(s, "store"))
            {
                return "Reopen Mara's store for the seeds";
            }
            return "Collect Nora's envelope at Mara's counter";
        }

        public static string Greeting(Townsperson npc, SaveData s, bool inside)
        {
            switch (npc)
            {
                case Townsperson.Cal: return s.bridgeRepaired ? "open" : "broken";
                case Townsperson.Mara:
                    if (!inside)
                    {
                        return ExpansionRules.Repaired(s, "store") ? "opening" : "shut";
                    }
                    if (s.beansPlanted)
                    {
                        return "growing";
                    }
                    return s.beanSeedsPurchased ? "sold" : "counter";
                case Townsperson.Eli: return s.minecartHeld != "0" ? "held" : s.minecartRounds > 0 ? "mapped" : "hello";
                case Townsperson.Nora:
                    if (s.beansPlanted)
                    {
                        return "planted";
                    }
                    return s.gardenPromised ? "waiting" : "ask";
                case Townsperson.Inez: return s.powerRestored ? "lit" : "dark";
                default: throw new System.ArgumentOutOfRangeException("npc");
            }
        }

        public static string Format(string text, SaveData s)
        {
            if (text.IndexOf('{') < 0)
            {
                return text;
            }
            if (text == "{workOrder}")
            {
                return "North Power Station " + Mark(s, "station") + "    River Pump House " + Mark(s, "pump") + "\nWorkshop House " + Mark(s, "workshop") + "    Electrical parts " + ExpansionRules.Parts(s) + "/3\nSupport timber " + s.wood + "/" + ExpansionRules.PowerCost + " wood";
            }
            return text.Replace("{bridge}", GameRules.BridgeWoodCost.ToString())
                .Replace("{store}", WorldLayout.FindBuilding("store").WoodCost.ToString())
                .Replace("{axe}", TownEconomy.AxePrice.ToString()).Replace("{entry}", TownEconomy.EntryWood.ToString()).Replace("{vote}", ElectionHonor.ToString())
                .Replace("{power}", ExpansionRules.PowerCost.ToString());
        }

        private static string Mark(SaveData s, string id)
        {
            return ExpansionRules.Repaired(s, id) ? "[ready]" : "[needs repair]";
        }
    }
}
