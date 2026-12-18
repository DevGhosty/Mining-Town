using System;
using System.Collections.Generic;
using System.IO;

namespace MiningTown
{
    public static class GameRules
    {
        public const string GameId = "mining-town-save-prototype";
        public const int SaveVersion = 6;
        public const int WoodPerNode = 2;
        public const int HouseHonorReward = 20;
        public const int BridgeWoodCost = 12;
        public const int BridgeHonorReward = 20;
        public const int RepairableHouseCount = 9;
        public const string MineMessage = "Repair the river bridge to reach the mine landing.";

        public static bool TryCollect(SaveData state, int nodeId, out string message)
        {
            long now = TownEconomy.Now;
            if (nodeId < 0 || nodeId >= WorldLayout.Resources.Length)
            { message = "Unknown branch pile."; return false; }
            if (!TownEconomy.BranchAvailable(state, nodeId, now))
            { message = "These branches have already been collected."; return false; }
            if (!state.bridgeRepaired && WorldLayout.Resources[nodeId].Z > WorldLayout.RiverNorth)
            { message = "Repair the bridge to reach these supplies."; return false; }
            if (!state.forestTrailCleared && WorldLayout.Resources[nodeId].X < -32f
                && WorldLayout.Resources[nodeId].Z < WorldLayout.RiverSouth)
            { message = "Clear the western forest trail to reach these supplies."; return false; }
            int patch = Array.IndexOf(TownEconomy.WindfallIds, nodeId);
            if (state.collectedWoodIds.Contains(nodeId))
            {
                state.extraBranchPickups++;
            }
            else
            {
                state.collectedWoodIds.Add(nodeId);
            }
            if (patch >= 0)
            {
                state.windfallReadyAt[patch] = TownEconomy.ScheduleBranchReturn(now);
            }
            state.wood += WoodPerNode;
            message = "Picked up fallen branches. +2 wood.";
            return true;
        }

        public static bool CanRepairBuilding(SaveData state, string id, out string message)
        {
            BuildingDefinition building = WorldLayout.FindBuilding(id);
            if (building == null) { message = "Unknown building."; return false; }
            if (!building.CanRepair)
            { message = "These ruins cannot be repaired yet."; return false; }
            if (state.repairedBuildingIds.Contains(id))
            { message = building.Name + " is already repaired."; return false; }
            if (!ExpansionRules.CanRepair(state, id, out message))
            {
                return false;
            }
            if (state.wood < building.WoodCost)
            { message = "You need " + building.WoodCost + " wood to repair " + building.Name + "."; return false; }
            return true;
        }

        public static bool TryRepairBuilding(SaveData state, string id, out string message)
        {
            if (!CanRepairBuilding(state, id, out message))
            {
                return false;
            }
            BuildingDefinition building = WorldLayout.FindBuilding(id);
            state.wood -= building.WoodCost;
            state.honor += HouseHonorReward;
            state.repairedBuildingIds.Add(id);
            state.houseRepaired = state.repairedBuildingIds.Contains("miner");
            message = building.Name + " repaired! +20 Honor.";
            return true;
        }

        public static bool CanRepairBridge(SaveData state, out string message)
        {
            if (state.bridgeRepaired)
            { message = "The bridge is open. Eli is in the mine landing across the river."; return false; }
            if (state.wood < BridgeWoodCost)
            { message = "You need 12 wood to repair the bridge."; return false; }
            message = "";
            return true;
        }

        public static bool TryRepairBridge(SaveData state, out string message)
        {
            if (!CanRepairBridge(state, out message))
            {
                return false;
            }
            state.wood -= BridgeWoodCost;
            state.honor += BridgeHonorReward;
            state.bridgeRepaired = true;
            message = "Bridge repaired! +20 Honor. You can now cross the river.";
            return true;
        }

        public static bool TryMove(SaveData state, float dx, float dz)
        {
            return TryMove(state, dx, dz, Array.Empty<SceneryFootprint>());
        }

        internal static bool TryMove(SaveData state, float dx, float dz, IReadOnlyList<SceneryFootprint> scenery)
        {
            if (!WorldLayout.Finite(dx) || !WorldLayout.Finite(dz))
            {
                return false;
            }
            dx = Math.Max(-0.3f, Math.Min(0.3f, dx));
            dz = Math.Max(-0.3f, Math.Min(0.3f, dz));
            float x = state.playerX, z = state.playerZ;
            if (dx != 0 && WorldLayout.IsWalkable(x + dx, z, state)
                && !HitsTimber(x, z, x + dx, z, state) && !SceneryFootprint.BlocksStep(scenery, x, z, x + dx, z))
            {
                x += dx;
            }
            if (dz != 0 && WorldLayout.IsWalkable(x, z + dz, state)
                && !HitsTimber(x, z, x, z + dz, state) && !SceneryFootprint.BlocksStep(scenery, x, z, x, z + dz))
            {
                z += dz;
            }
            bool moved = x != state.playerX || z != state.playerZ;
            state.playerX = x; state.playerY = 1f; state.playerZ = z;
            return moved;
        }

        private static bool HitsTimber(float fromX, float fromZ, float toX, float toZ, SaveData s)
        {
            for (int i = 0; i < TownEconomy.TimberTrees.Length; i++)
            {
                ResourcePoint tree = TownEconomy.TimberTrees[i];
                float x = toX - tree.X, z = toZ - tree.Z;
                float distance = x * x + z * z;
                if (distance >= .30f || s.felledTreeIds.Contains(i))
                {
                    continue;
                }
                float oldX = fromX - tree.X, oldZ = fromZ - tree.Z;
                if (distance < oldX * oldX + oldZ * oldZ)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool Validate(SaveData data, out string error)
        {
            error = null;
            if (data == null)
            {
                error = "The save is empty.";
            }
            else if (data.gameId != GameId)
            {
                error = "This is not a Mining Town save.";
            }
            else if (data.version != SaveVersion)
            {
                error = "Unsupported save version: " + data.version + ".";
            }
            else if (data.collectedWoodIds == null || data.repairedBuildingIds == null)
            {
                error = "A required progress list is missing.";
            }
            else
            {
                var nodes = new HashSet<int>();
                foreach (int id in data.collectedWoodIds)
                {
                    if (id < 0 || id >= WorldLayout.Resources.Length || !nodes.Add(id))
                    {
                        error = "Invalid or repeated resource ID.";
                        return false;
                    }

                    if (!data.bridgeRepaired && WorldLayout.Resources[id].Z > WorldLayout.RiverNorth)
                    {
                        error = "Supplies beyond the river require a repaired bridge.";
                        return false;
                    }
                }

                var repairs = new HashSet<string>();
                long spent = data.bridgeRepaired ? BridgeWoodCost : 0;
                foreach (string id in data.repairedBuildingIds)
                {
                    BuildingDefinition building = WorldLayout.FindBuilding(id);
                    if (building == null || !building.CanRepair || !repairs.Add(id))
                    {
                        error = "Invalid or repeated building repair.";
                        return false;
                    }

                    spent += building.WoodCost;
                }

                spent += (data.forestTrailCleared ? ExpansionRules.TrailCost : 0) + (data.powerRestored ? ExpansionRules.PowerCost : 0);
                if (!TownEconomy.Validate(data, out error))
                {
                    return false;
                }

                spent += (long)data.paidCartRounds * TownEconomy.EntryWood;
                if (data.legacySeedTrade)
                {
                    spent += 2;
                }

                long gathered = ((long)nodes.Count + data.extraBranchPickups) * WoodPerNode + data.felledTreeIds.Count * TownEconomy.TimberYield;
                int gardenHonor = data.beansPlanted ? TownNpcRules.GardenHonor : 0;
                int expectedHonor = (data.ruinsSurvey == 3 ? 10 : 0) + gardenHonor + ExpansionRules.ExtraHonor(data) + repairs.Count * HouseHonorReward + (data.bridgeRepaired ? BridgeHonorReward : 0);
                if (data.wood < 0 || data.wood != gathered - spent || data.honor != expectedHonor || data.houseRepaired != repairs.Contains("miner") || data.ruinsSurvey < 0 || data.ruinsSurvey > 3)
                {
                    error = "Resources, Honor and repairs do not match.";
                }
                else if (!WorldLayout.Finite(data.playerY) || Math.Abs(data.playerY - 1f) > 0.01f || !WorldLayout.IsWalkable(data.playerX, data.playerZ, data) || (!data.bridgeRepaired && data.playerZ >= WorldLayout.RiverSouth))
                {
                    error = "The saved player position is not accessible.";
                }
            }
            if (error == null && !ExpansionRules.Validate(data, out error))
            {
                return false;
            }
            if (error == null && !TownNpcRules.Validate(data, out error))
            {
                return false;
            }
            return error == null;
        }

        public static SaveData UpgradeIfNeeded(SaveData input)
        {
            if (input == null)
            {
                return null;
            }
            if (input.version == 4 || input.version == 5)
            {
                SaveData current = input.Copy();
                current.version = SaveVersion;
                current.felledTreeIds = new List<int>();
                current.windfallReadyAt = new long[TownEconomy.WindfallIds.Length];
                current.extraBranchPickups = current.cartDoubles = current.paidCartRounds = 0;
                current.ownsAxe = false;
                current.coins = current.minecartHeld = "0";
                current.legacyCartRounds = current.minecartRounds;
                current.legacyMayor = current.electedMayor;
                current.legacySeedTrade = current.beanSeedsPurchased;
                current.legacyWorkshopStore = input.version == 5 && current.repairedBuildingIds != null
                    && current.repairedBuildingIds.Contains("workshop");
                if (input.version == 4)
                {
                    current.ruinsSurvey = 0;
                    current.minecartBestBanked = current.minecartBestScore.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    current.minecartBestDoubleStreak = current.minecartBestStreak;
                }
                else if (string.IsNullOrEmpty(current.minecartBestBanked))
                {
                    current.minecartBestBanked = "0";
                }
                return current;
            }
            if (input.version == 3)
            {
                SaveData v4 = input.Copy();
                v4.version = 4;
                v4.gardenPromised = v4.beanSeedsPurchased = v4.beansPlanted = v4.electedMayor = false;
                return UpgradeIfNeeded(v4);
            }
            if (input.version == 2)
            {
                SaveData v3 = input.Copy();
                v3.version = 3;
                v3.recoveredSupplyIds = new List<string>();
                v3.inspectedLandmarkIds = new List<string>();
                v3.forestTrailCleared = false; v3.powerRestored = false;
                v3.minecartRounds = v3.minecartBestScore = v3.minecartBestStreak = 0;
                v3.activePlaySeconds = 0;
                return UpgradeIfNeeded(v3);
            }
            if (input.version != 1)
            {
                return input;
            }
            if (input.gameId != GameId || input.collectedWoodIds == null)
            {
                throw new InvalidDataException("Invalid v1 save.");
            }
            var ids = new HashSet<int>();
            foreach (int id in input.collectedWoodIds)
                if (id < 0 || id > 4 || !ids.Add(id))
                {
                    throw new InvalidDataException("Invalid v1 resource ID.");
                }
            int wood = ids.Count * WoodPerNode - (input.houseRepaired ? 5 : 0);
            if (wood < 0 || input.wood != wood || input.honor != (input.houseRepaired ? 20 : 0) || !WorldLayout.Finite(input.playerX) || !WorldLayout.Finite(input.playerZ) || input.playerX < -9 || input.playerX > 9 || input.playerZ < -6 || input.playerZ > 6)
            {
                throw new InvalidDataException("Invalid v1 progress.");
            }
            SaveData upgraded = input.Copy();
            upgraded.version = 2;
            upgraded.repairedBuildingIds = new List<string>();
            if (upgraded.houseRepaired)
            {
                upgraded.repairedBuildingIds.Add("miner");
            }
            upgraded.bridgeRepaired = false;
            return UpgradeIfNeeded(upgraded);
        }
    }
}
