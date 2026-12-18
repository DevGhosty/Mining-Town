using System.Collections;
using UnityEngine;

namespace MiningTown
{
    public sealed partial class MiningTownPrototype
    {
        private readonly GameObject[] timberCrowns = new GameObject[TownEconomy.TimberTrees.Length];
        private readonly GameObject[] timberStumps = new GameObject[TownEconomy.TimberTrees.Length];
        private GameObject swingAxe;
        private Coroutine chopMotion;
        private int fallingTree = -1;
        private float nextWindfallCheck;

        private void BuildForestry()
        {
            if (art == null)
            {
                foreach (GameObject branches in bundles)
                {
                    HideGeometry(branches.transform);
                    MakeStick(branches.transform, new Vector3(0,.14f,0), 63, 1.28f);
                    MakeStick(branches.transform, new Vector3(.12f,.17f,.14f), -52, 1.04f);
                    MakeStick(branches.transform, new Vector3(-.28f,.15f,.07f), 20, .54f);
                }
            }
            Transform grove = Group("Blazed timber trees").transform;
            Material bark = Colored(new Color(.33f,.24f,.17f));
            for (int i = 0; i < TownEconomy.TimberTrees.Length; i++)
            {
                ResourcePoint p = TownEconomy.TimberTrees[i];
                Transform root = Group("Timber tree " + (i + 1), grove).transform;
                root.position = new Vector3(p.X,0,p.Z);
                Transform standing = Group("Standing tree", root).transform;
                Transform stump = Group("Cut stump", root).transform;
                timberCrowns[i] = standing.gameObject;
                timberStumps[i] = stump.gameObject;
                float height = 5.55f + i % 3 * .27f;
                if (art != null)
                {
                    DrawTree(standing, root.position, i % 3 != 2, height, solidTrunk: false);
                    Picture("Blaze", standing, root.position + sceneCamera.transform.up * .67f - Vector3.forward * .13f, .40f);
                    Picture("Stump", stump, root.position + Vector3.up * .065f, 1.5f);
                }
                else
                {
                    Shape("Bark", PrimitiveType.Cylinder, new Vector3(0,1.25f,0), new Vector3(.78f,1.25f,.78f), bark, standing);
                    Shape("Crown", PrimitiveType.Sphere, new Vector3(0,3.5f,0), new Vector3(3.5f,height*.70f,3.2f), foliage, standing);
                    Shape("Timber blaze", PrimitiveType.Cube, new Vector3(0,.91f,-.37f), new Vector3(.30f,.16f,.06f), cream, standing);
                    Shape("Cut stump", PrimitiveType.Cylinder, new Vector3(0,.28f,0), new Vector3(.85f,.28f,.85f), bark, stump);
                }
            }
            swingAxe = Group("Axe swing", player);
            if (art != null)
            {
                Picture("FellingAxe", swingAxe.transform, swingAxe.transform.position, .78f);
            }
            else
            {
                Shape("Haft", PrimitiveType.Cube, new Vector3(0, .36f, 0), new Vector3(.08f, .70f, .08f), timber, swingAxe.transform);
                Shape("Head", PrimitiveType.Cube, new Vector3(.12f, .67f, 0), new Vector3(.35f, .22f, .1f), slate, swingAxe.transform);
            }
            swingAxe.SetActive(false);
        }

        private void MakeStick(Transform root, Vector3 center, float yaw, float length)
        {
            var stick = Shape("Fallen branch", PrimitiveType.Cube, center, new Vector3(.085f,.075f,length), timber, root);
            stick.transform.localRotation = Quaternion.Euler(0,yaw,0);
        }

        private void RefreshWoodland(bool sessionChanged = false)
        {
            SaveData state = saves.State;
            long now = TownEconomy.Now;
            for (int i = 0; i < bundles.Count; i++)
            {
                int patch = System.Array.IndexOf(TownEconomy.WindfallIds, i);
                if (patch < 0)
                {
                    bundles[i].SetActive(!state.collectedWoodIds.Contains(i));
                }
                else if (!state.collectedWoodIds.Contains(i))
                {
                    ResourcePoint original = WorldLayout.Resources[i];
                    GameObject bundle = bundles[i];
                    bundle.transform.position = new Vector3(original.X, bundle.transform.position.y, original.Z);
                    bundle.SetActive(true);
                }
                else if (sessionChanged || state.windfallReadyAt[patch] > now)
                {
                    bundles[i].SetActive(false);
                }
            }
            if (sessionChanged)
            {
                GrowReadyBranches(now, loading: true);
            }
            for (int i = 0; i < timberCrowns.Length; i++)
            {
                if (i == fallingTree)
                {
                    continue;
                }
                bool cut = saves.State.felledTreeIds.Contains(i);
                timberCrowns[i].SetActive(!cut);
                timberStumps[i].SetActive(cut);
            }
        }

        private void RefreshWindfalls()
        {
            if (Time.unscaledTime < nextWindfallCheck)
            {
                return;
            }
            nextWindfallCheck = Time.unscaledTime + .5f;
            GrowReadyBranches(TownEconomy.Now, loading: false);
        }

        private void GrowReadyBranches(long now, bool loading)
        {
            for (int patch = 0; patch < TownEconomy.WindfallIds.Length; patch++)
            {
                int id = TownEconomy.WindfallIds[patch];
                GameObject bundle = bundles[id];
                if (bundle.activeSelf || !TownEconomy.BranchAvailable(saves.State, id, now))
                {
                    continue;
                }
                Vector3 position = WindfallPosition(id, saves.State.windfallReadyAt[patch]);
                position.y = bundle.transform.position.y;
                Vector3 view = sceneCamera.WorldToViewportPoint(position);
                if (!loading && view.z > 0 && view.x > -.08f && view.x < 1.08f && view.y > -.08f && view.y < 1.08f)
                {
                    continue;
                }
                bundle.transform.position = position;
                bundle.SetActive(true);
            }
        }

        private Vector3 WindfallPosition(int id, long returnTime)
        {
            ResourcePoint original = WorldLayout.Resources[id];
            Vector3 origin = new Vector3(original.X, 0, original.Z);
            // The saved return time also seeds the location, so reloading does not move a bundle.
            var random = new System.Random(returnTime.GetHashCode() ^ id);
            for (int attempt = 0; attempt < 24; attempt++)
            {
                float angle = (float)random.NextDouble() * 2f * Mathf.PI;
                float distance = 1.5f + (float)random.NextDouble() * 3.2f;
                Vector3 candidate = origin + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * distance;
                bool sameBank = (candidate.z > WorldLayout.RiverNorth) == (origin.z > WorldLayout.RiverNorth);
                bool behindTrail = candidate.x < -32f && candidate.z < WorldLayout.RiverSouth;
                if (!sameBank || behindTrail || !WorldLayout.IsWalkable(candidate.x, candidate.z, false) || IsOnRoad(candidate))
                {
                    continue;
                }
                if (WindfallHasRoom(candidate))
                {
                    return candidate;
                }
            }
            return origin;
        }

        private bool WindfallHasRoom(Vector3 candidate)
        {
            foreach (SceneryFootprint footprint in outdoorScenery)
            {
                if (footprint.Contains(candidate.x, candidate.z))
                {
                    return false;
                }
            }
            foreach (ResourcePoint resource in WorldLayout.Resources)
            {
                if ((candidate - new Vector3(resource.X, 0, resource.Z)).sqrMagnitude < 1.21f)
                {
                    return false;
                }
            }
            foreach (ResourcePoint tree in TownEconomy.TimberTrees)
            {
                if ((candidate - new Vector3(tree.X, 0, tree.Z)).sqrMagnitude < 1.21f)
                {
                    return false;
                }
            }
            return true;
        }

        private void ConsiderTrees(ref Target target, ref float best)
        {
            for (int i = 0; i < timberCrowns.Length; i++)
            {
                if (saves.State.felledTreeIds.Contains(i))
                {
                    continue;
                }
                ResourcePoint p = TownEconomy.TimberTrees[i];
                float distance = Distance(p.X, p.Z);
                if (distance >= best || !TownEconomy.Reachable(p, saves.State))
                {
                    continue;
                }
                best = distance;
                target = new Target { Kind = "tree", NodeId = i, Prompt = saves.State.ownsAxe
                    ? "[E] Fell marked tree (+20 wood)" : "Marked timber tree  /  Buy a felling axe from Mara" };
            }
        }

        private void FellTree(int id)
        {
            if (fallingTree >= 0)
            {
                return;
            }
            if (!saves.Chop(id))
            {
                return;
            }
            PlayGameplayEffect(axeSound);
            fallingTree = id;
            chopMotion = StartCoroutine(ShowFelling(id));
        }

        private IEnumerator ShowFelling(int id)
        {
            Transform tree = timberCrowns[id].transform;
            tree.gameObject.SetActive(true);
            timberStumps[id].SetActive(true);
            float side = tree.position.x >= player.position.x ? 1 : -1;
            Vector3 axis = sceneCamera.transform.forward;
            swingAxe.transform.localPosition = new Vector3(side * .32f, -.55f, -.3f);
            swingAxe.SetActive(true);
            float elapsed = 0f;
            while (elapsed < .55f)
            {
                if (interfaceScreen != InterfaceScreen.Playing)
                {
                    yield return null;
                    continue;
                }
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / .55f);
                swingAxe.transform.rotation = Quaternion.AngleAxis(side * Mathf.Lerp(54,-67,Mathf.Min(1,t*3)), axis);
                swingAxe.SetActive(t < .48f);
                tree.rotation = Quaternion.AngleAxis(-side * 78 * t * t, axis);
                yield return null;
            }
            ResetFelling();
            RefreshWoodland();
        }

        private void ResetFelling()
        {
            if (fallingTree >= 0)
            {
                timberCrowns[fallingTree].transform.rotation = Quaternion.identity;
            }
            fallingTree = -1;
            chopMotion = null;
            if (swingAxe != null)
            {
                swingAxe.SetActive(false);
            }
        }
    }
}
