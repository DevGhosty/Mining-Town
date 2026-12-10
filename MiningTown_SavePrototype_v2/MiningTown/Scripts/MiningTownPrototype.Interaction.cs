using UnityEngine;

namespace MiningTown
{
    public sealed partial class MiningTownPrototype
    {
        private struct Target
        {
            public string Kind, Id;
            public int NodeId;
            public Townsperson Person;
            public string Prompt;
        }

        private float Distance(float x, float z)
        { return Vector2.Distance(new Vector2(player.position.x, player.position.z), new Vector2(x, z)); }

        private Target NearestTarget()
        {
            Target target = new Target { Kind = "", Prompt = "" };
            float best = 2.1f;
            for (int i = 0; i < WorldLayout.Resources.Length; i++)
            {
                if (!bundles[i].activeSelf)
                {
                    continue;
                }
                ResourcePoint p = WorldLayout.Resources[i];
                float distance = Distance(p.X, p.Z);
                if (distance < best)
                {
                    best = distance;
                    target = new Target { Kind = "wood", NodeId = i, Prompt = "[E] Collect wood  /  Pick up fallen branches (+2)" };
                }
            }
            foreach (BuildingDefinition house in WorldLayout.Buildings)
            {
                float distance = Distance(house.DoorX, house.DoorZ);
                if (distance >= best)
                {
                    continue;
                }
                best = distance;
                string prompt = !house.CanRepair ? "[E] Inspect the abandoned ruins"
                    : saves.State.repairedBuildingIds.Contains(house.Id) ? house.Name + " is restored."
                    : "[E] Repair " + house.Name + " (" + saves.State.wood + " / " + house.WoodCost + " wood)";
                if (house.Id == "store" && MaraIsInside)
                {
                    target = new Target
                    {
                        Kind = "shop",
                        Prompt = "[E] Enter Mara's General Store"
                    };
                }
                else
                {
                    target = new Target
                    {
                        Kind = "house",
                        Id = house.Id,
                        Prompt = prompt
                    };
                }
            }
            float bridgeDistance = Mathf.Min(Distance(WorldLayout.BridgeX, WorldLayout.BridgeApproachZ),
                Distance(WorldLayout.BridgeX, WorldLayout.RiverNorth + 1.5f));
            if (bridgeDistance < best)
            {
                best = bridgeDistance;
                target = new Target { Kind = "bridge", Prompt = saves.State.bridgeRepaired
                    ? "Bridge restored. You can cross the river."
                    : "[E] Repair bridge (" + saves.State.wood + " / " + GameRules.BridgeWoodCost + " wood)" };
            }
            float mineDistance = Distance(WorldLayout.MineX, WorldLayout.MineDoorZ);
            if (mineDistance < best)
            {
                best = mineDistance;
                target = new Target { Kind = "mine", Prompt = "[E] Enter the old mine landing" };
            }
            ConsiderTrees(ref target, ref best);
            ConsiderValleyTargets(ref target, ref best);
            ConsiderTownspeople(ref target, ref best);
            return target;
        }

        private void Interact()
        {
            if (conversation.Mode != NpcMode.Exploring || interfaceScreen != InterfaceScreen.Playing || mapOpen || pendingAction != null)
            {
                return;
            }
            Target target = NearestTarget();
            recentActionAt = Time.unscaledTime;
            switch (target.Kind)
            {
                case "trail": saves.ClearForestTrail(); break;
                case "supply": saves.RecoverSupply(target.Id); break;
                case "landmark": saves.InspectLandmark(target.Id); break;
                case "power": RestorePowerWithCue(); break;
                case "trailNote": saves.ShowMessage("Forester's note: Shore up the blocked trail with 6 wood. My tool chest is farther west in the woods."); break;
                case "npc": TalkTo(target.Person); break;
                case "shop":
                    if (conversation.EnterStore(saves.State))
                    {
                        ApplyNpcLocation(false);
                    }
                    break;
                case "tree": FellTree(target.NodeId); break;
                case "wood": saves.Collect(target.NodeId); break;
                case "house": RepairBuildingWithCue(target.Id); break;
                case "bridge": RepairBridgeWithCue(); break;
                case "mine":
                    if (conversation.EnterMine(saves.State))
                    {
                        ApplyNpcLocation(false);
                    }
                    else
                    {
                        saves.ShowMineMessage();
                    }
                    break;
            }
        }

        private bool RepairBuildingWithCue(string id)
        {
            int before = saves.State.repairedBuildingIds.Count;
            saves.RepairBuilding(id);
            if (saves.State.repairedBuildingIds.Count == before)
            {
                return false;
            }
            PlayGameplayEffect(houseRepairCue);
            return true;
        }

        private bool RepairBridgeWithCue()
        {
            bool before = saves.State.bridgeRepaired;
            saves.RepairBridge();
            if (saves.State.bridgeRepaired == before)
            {
                return false;
            }
            PlayGameplayEffect(bridgeRepairCue);
            return true;
        }

        private bool RestorePowerWithCue()
        {
            bool before = saves.State.powerRestored;
            saves.RestorePower();
            if (saves.State.powerRestored == before)
            {
                return false;
            }
            PlayGameplayEffect(houseRepairCue);
            return true;
        }
    }
}
