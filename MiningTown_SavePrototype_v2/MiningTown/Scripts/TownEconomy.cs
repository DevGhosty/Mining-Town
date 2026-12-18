using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;

namespace MiningTown
{
    public static class TownEconomy
    {
        public const int EntryWood = 2;
        public const int AxePrice = 6;
        public const int TimberYield = 20;
        public const int MinimumBranchReturnSeconds = 45;
        public const int MaximumBranchReturnSeconds = 90;
        public static readonly int[] WindfallIds = { 0, 28, 43 };
        private static readonly Random BranchRandom = new Random();
        public static readonly ResourcePoint[] TimberTrees =
        {
            new ResourcePoint(-10.5f, -23f), new ResourcePoint(-10f, -5.2f),
            new ResourcePoint(-22.5f, 4.7f), new ResourcePoint(6.7f, 14.6f),
            new ResourcePoint(24f, 4f), new ResourcePoint(-28f, -13f),
            new ResourcePoint(-39f, 6f), new ResourcePoint(-48f, -13f),
            new ResourcePoint(19.5f, 34.8f), new ResourcePoint(-22f, 33.5f),
            new ResourcePoint(35f, 53f), new ResourcePoint(6f, 55f)
        };

        public static int DoubleChance(int wins) { return 80 - 10 * Math.Min(wins, 7); }
        public static long Now { get { return DateTime.UtcNow.Ticks / TimeSpan.TicksPerSecond; } }

        public static bool TryAmount(string text, out BigInteger value)
        {
            value = BigInteger.Zero;
            return !string.IsNullOrEmpty(text) && (text.Length == 1 || text[0] != '0') &&
                BigInteger.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) && value.Sign >= 0;
        }

        public static BigInteger Amount(string text)
        {
            return BigInteger.Parse(text, NumberStyles.None, CultureInfo.InvariantCulture);
        }
        private static string Digits(BigInteger value) { return value.ToString(CultureInfo.InvariantCulture); }
        public static string Display(string digits)
        {
            if (digits.Length <= 9)
            {
                return digits;
            }
            return digits[0] + "." + digits.Substring(1, 2) + "e" + (digits.Length - 1);
        }
        public static string PrizeLabel(string digits) { return Display(digits) + (digits == "1" ? " coin" : " coins"); }

        public static bool BranchAvailable(SaveData s, int id, long now)
        {
            if (!s.collectedWoodIds.Contains(id))
            {
                return true;
            }
            int patch = Array.IndexOf(WindfallIds, id);
            return patch >= 0 && s.windfallReadyAt[patch] <= now;
        }

        public static long ScheduleBranchReturn(long now)
        {
            return now + BranchRandom.Next(MinimumBranchReturnSeconds, MaximumBranchReturnSeconds + 1);
        }

        public static bool Reachable(ResourcePoint point, SaveData s)
        {
            if (point.Z > WorldLayout.RiverNorth)
            {
                return s.bridgeRepaired;
            }
            return point.X >= -32f || point.Z >= WorldLayout.RiverSouth || s.forestTrailCleared;
        }

        public static bool TryChop(SaveData s, int id, out string message)
        {
            if (!s.ownsAxe) { message = "Buy a felling axe from Mara for " + AxePrice + " coins."; return false; }
            if (id < 0 || id >= TimberTrees.Length || !Reachable(TimberTrees[id], s))
            { message = "You cannot reach that tree."; return false; }
            if (s.felledTreeIds.Contains(id)) { message = "Only the stump remains."; return false; }
            s.felledTreeIds.Add(id);
            s.wood += TimberYield;
            message = "Tree felled. +" + TimberYield + " wood.";
            return true;
        }

        public static bool CanBuyAxe(SaveData s, out string reason)
        {
            reason = "";
            if (!ExpansionRules.Repaired(s, "store"))
            {
                reason = "Reopen the General Store first.";
            }
            else if (s.ownsAxe)
            {
                reason = "You already own the felling axe.";
            }
            else if (Amount(s.coins) < AxePrice)
            {
                reason = "The axe costs " + AxePrice + " coins. Bank a prize in the old mine.";
            }
            return reason.Length == 0;
        }

        public static bool TryBuyAxe(SaveData s, out string message)
        {
            if (!CanBuyAxe(s, out message))
            {
                return false;
            }
            s.coins = Digits(Amount(s.coins) - AxePrice);
            s.ownsAxe = true;
            message = "Felling axe purchased. Chop a marked timber tree for " + TimberYield + " wood.";
            return true;
        }

        public static bool TryPickCart(SaveData s, int prize, out string message)
        {
            if (!s.bridgeRepaired) { message = "Repair the bridge and enter the mine first."; return false; }
            if (s.minecartHeld != "0") { message = "You already have a cart on the table."; return false; }
            if (s.wood < EntryWood) { message = "Bring " + EntryWood + " wood to play."; return false; }
            if (prize < 1 || prize > 3) { message = "Choose one of the three carts."; return false; }
            s.wood -= EntryWood;
            s.paidCartRounds++;
            s.minecartHeld = Digits(prize);
            s.cartDoubles = 0;
            message = "Cart opened. Bank your coins or spin to double them.";
            return true;
        }

        public static bool TryBank(SaveData s, out string message)
        {
            if (s.minecartHeld == "0") { message = "Pick a cart first."; return false; }
            BigInteger prize = Amount(s.minecartHeld);
            s.coins = Digits(Amount(s.coins) + prize);
            if (prize > Amount(s.minecartBestBanked))
            {
                s.minecartBestBanked = s.minecartHeld;
            }
            message = "Banked " + PrizeLabel(s.minecartHeld) + ".";
            CloseRound(s);
            return true;
        }

        public static bool TryResolveSpin(SaveData s, int roll, out string message)
        {
            if (s.minecartHeld == "0" || roll < 0 || roll >= 10000)
            { message = "There is no spin to resolve."; return false; }
            if (roll >= DoubleChance(s.cartDoubles) * 100)
            {
                CloseRound(s);
                message = "Bust. Your wallet is safe.";
                return true;
            }
            s.minecartHeld = Digits(Amount(s.minecartHeld) * 2);
            s.cartDoubles++;
            s.minecartBestDoubleStreak = Math.Max(s.minecartBestDoubleStreak, s.cartDoubles);
            message = "Double! The cart now holds " + PrizeLabel(s.minecartHeld) + ".";
            return true;
        }

        private static void CloseRound(SaveData s)
        {
            s.minecartRounds++;
            s.minecartHeld = "0";
            s.cartDoubles = 0;
        }

        public static bool Validate(SaveData s, out string error)
        {
            error = null;
            BigInteger wallet, held, best;
            if (!TryAmount(s.coins, out wallet) || !TryAmount(s.minecartHeld, out held) || !TryAmount(s.minecartBestBanked, out best))
            {
                error = "Invalid saved coin amount.";
            }
            else if (s.legacyCartRounds < 0 || s.paidCartRounds < 0 || s.cartDoubles < 0 || s.minecartBestDoubleStreak < s.cartDoubles || (long)s.minecartRounds != (long)s.legacyCartRounds + s.paidCartRounds - (held.IsZero ? 0 : 1) || (s.paidCartRounds > 0 && !s.bridgeRepaired) || (!held.IsZero && s.paidCartRounds == 0) || (held.IsZero && s.cartDoubles != 0) || (s.minecartRounds == 0 && best > 0))
            {
                error = "Invalid minecart round history.";
            }
            else if (wallet + (s.ownsAxe ? AxePrice : 0) > best * (s.paidCartRounds - (held.IsZero ? 0 : 1)))
            {
                error = "The wallet exceeds the proceeds of completed rounds.";
            }
            else if (!held.IsZero && (s.cartDoubles > s.minecartHeld.Length * 4L || !IsPossiblePrize(held, s.cartDoubles)))
            {
                error = "Invalid prize in the selected cart.";
            }
            else if (s.ownsAxe && !ExpansionRules.Repaired(s, "store"))
            {
                error = "The axe requires an open store.";
            }
            else if (s.felledTreeIds == null || s.windfallReadyAt == null || s.windfallReadyAt.Length != WindfallIds.Length || s.extraBranchPickups < 0 || (s.extraBranchPickups > 0 && !Array.Exists(WindfallIds, s.collectedWoodIds.Contains)))
            {
                error = "Invalid woodland record.";
            }
            else
            {
                var ids = new HashSet<int>();
                foreach (int id in s.felledTreeIds)
                    if (!s.ownsAxe || id < 0 || id >= TimberTrees.Length || !ids.Add(id) || !Reachable(TimberTrees[id], s))
                    {
                        error = "Invalid or repeated felled tree.";
                        break;
                    }

                for (int i = 0; i < WindfallIds.Length; i++)
                    if (s.windfallReadyAt[i] < 0 || (s.windfallReadyAt[i] > 0 && !s.collectedWoodIds.Contains(WindfallIds[i])))
                    {
                        error = "Invalid branch return time.";
                    }
            }
            return error == null;
        }

        private static bool IsPossiblePrize(BigInteger held, int doubles)
        {
            BigInteger cart = held >> doubles;
            return cart >= 1 && cart <= 3 && (cart << doubles) == held;
        }
    }
}
