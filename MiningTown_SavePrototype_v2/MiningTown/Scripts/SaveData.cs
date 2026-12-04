using System;
using System.Collections.Generic;

namespace MiningTown
{
    // Plain data only. Unity's JsonUtility serializes these public fields.
    [Serializable]
    public sealed class SaveData
    {
        public string gameId;
        public int version;
        public int wood;
        public int honor;
        public bool houseRepaired;
        public List<string> repairedBuildingIds;
        public bool bridgeRepaired;
        public RuinsSurveyProgress ruinsSurvey;
        public List<int> collectedWoodIds;
        public float playerX;
        public float playerY;
        public float playerZ;
        public string savedAtUtc;
        public List<string> recoveredSupplyIds;
        public List<string> inspectedLandmarkIds;
        public bool forestTrailCleared, powerRestored;
        public int minecartRounds;
        public string minecartBestBanked;
        public int minecartBestDoubleStreak;
        public float activePlaySeconds;
        public bool gardenPromised, beanSeedsPurchased, beansPlanted, electedMayor;

        public static SaveData NewGame()
        {
            return new SaveData
            {
                gameId = GameRules.GameId,
                version = GameRules.SaveVersion,
                collectedWoodIds = new List<int>(),
                repairedBuildingIds = new List<string>(),
                playerX = WorldLayout.SpawnX,
                playerY = 1f,
                playerZ = WorldLayout.SpawnZ,
                recoveredSupplyIds = new List<string>(),
                inspectedLandmarkIds = new List<string>(),
                savedAtUtc = ""
            };
        }

        public SaveData Copy()
        {
            return new SaveData
            {
                gameId = gameId, version = version, wood = wood, honor = honor,
                houseRepaired = houseRepaired,
                repairedBuildingIds = repairedBuildingIds == null ? null : new List<string>(repairedBuildingIds),
                bridgeRepaired = bridgeRepaired,
                ruinsSurvey = ruinsSurvey,
                collectedWoodIds = collectedWoodIds == null ? null : new List<int>(collectedWoodIds),
                playerX = playerX, playerY = playerY, playerZ = playerZ,
                savedAtUtc = savedAtUtc,
                recoveredSupplyIds = CopyIds(recoveredSupplyIds),
                inspectedLandmarkIds = CopyIds(inspectedLandmarkIds),
                forestTrailCleared = forestTrailCleared,
                powerRestored = powerRestored,
                minecartRounds = minecartRounds,
                minecartBestBanked = minecartBestBanked,
                minecartBestDoubleStreak = minecartBestDoubleStreak,
                activePlaySeconds = activePlaySeconds,
                gardenPromised = gardenPromised,
                beanSeedsPurchased = beanSeedsPurchased,
                beansPlanted = beansPlanted,
                electedMayor = electedMayor
            };
        }
        private static List<string> CopyIds(List<string> ids)
        {
            if (ids == null)
            {
                return null;
            }
            return new List<string>(ids);
        }
    }
}
