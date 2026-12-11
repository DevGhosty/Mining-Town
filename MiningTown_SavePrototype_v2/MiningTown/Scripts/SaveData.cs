using System;
using System.Collections.Generic;

namespace MiningTown
{
    [Serializable]
    public sealed class SaveData
    {
        public string gameId;
        public int version, wood, honor;
        public bool houseRepaired, bridgeRepaired;
        public List<string> repairedBuildingIds, recoveredSupplyIds, inspectedLandmarkIds;
        public List<int> collectedWoodIds, felledTreeIds;
        public float playerX, playerY, playerZ, activePlaySeconds;
        public string savedAtUtc;
        public bool forestTrailCleared, powerRestored;
        public bool chapterOneFinaleSeen;
        public bool gardenPromised, beanSeedsPurchased, beansPlanted, electedMayor;
        public int minecartRounds, minecartBestScore, minecartBestStreak, ruinsSurvey;
        public string minecartBestBanked, coins, minecartHeld;
        public int minecartBestDoubleStreak, cartDoubles, paidCartRounds, legacyCartRounds, extraBranchPickups;
        public long[] windfallReadyAt;
        public bool ownsAxe, legacySeedTrade, legacyWorkshopStore, legacyMayor;

        public static SaveData NewGame()
        {
            return new SaveData
            {
                gameId = GameRules.GameId, version = GameRules.SaveVersion,
                collectedWoodIds = new List<int>(), felledTreeIds = new List<int>(),
                repairedBuildingIds = new List<string>(), recoveredSupplyIds = new List<string>(),
                inspectedLandmarkIds = new List<string>(), windfallReadyAt = new long[TownEconomy.WindfallIds.Length],
                playerX = WorldLayout.SpawnX, playerY = 1f, playerZ = WorldLayout.SpawnZ,
                savedAtUtc = "", coins = "0", minecartHeld = "0", minecartBestBanked = "0"
            };
        }

        public SaveData Copy()
        {
            SaveData copy = (SaveData)MemberwiseClone();
            copy.collectedWoodIds = CloneList(collectedWoodIds);
            copy.felledTreeIds = CloneList(felledTreeIds);
            copy.repairedBuildingIds = CloneList(repairedBuildingIds);
            copy.recoveredSupplyIds = CloneList(recoveredSupplyIds);
            copy.inspectedLandmarkIds = CloneList(inspectedLandmarkIds);
            copy.windfallReadyAt = windfallReadyAt == null ? null : (long[])windfallReadyAt.Clone();
            return copy;
        }

        private static List<T> CloneList<T>(List<T> source)
        {
            return source == null ? null : new List<T>(source);
        }
    }
}
