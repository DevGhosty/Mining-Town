using UnityEngine;

namespace MiningTown
{
    public sealed partial class MiningTownPrototype
    {
        private enum MapIcon { Player, Goal, Wood, Cache, DamagedHouse, RestoredHouse, Resident, Arcade, Memory, Locked }
        private const int MapIconSize = 9;
        private static readonly Color MapOutline = new Color32(32, 32, 35, 255);
        private static readonly Color MapRoad = new Color32(151, 133, 97, 255);
        private static readonly Color MapSupply = new Color32(154, 208, 219, 255);
        private static readonly Color MapGoal = new Color32(163, 237, 201, 255);
        private static readonly Color MapStone = new Color32(127, 134, 138, 255);

        // Each row is one pixel high. The same icons go on the map and in its key.
        private static readonly string[][] MapIconArt =
        {
            new[] { "....#....", "...#W#...", "..#WGW#..", ".#WGGGW#.", "#WGGGGGW#", ".#WGGGW#.", "..#WGW#..", "...#W#...", "....#...." },
            new[] { "###...###", "#GG...GG#", "#G.....G#", ".........", ".........", ".........", "#G.....G#", "#GG...GG#", "###...###" },
            new[] { ".........", ".........", "..#####..", ".#TTTTD#.", "##DDTTD#.", "#TTDD###.", "#TTTDD#..", ".#####...", "........." },
            new[] { ".........", ".#######.", "#BBBBBBB#", "#BSSSSSB#", "#BBBBBBB#", "#SSDDSSS#", "#SSDDSSS#", ".#######.", "........." },
            new[] { "....#....", "...#S#...", "..#SSS#..", ".#SSSSS#.", "#SSSSSSS#", ".#TTTTT#.", ".#T#TTT#.", ".#T#TTT#.", ".#######." },
            new[] { "....#....", "...#T#...", "..#TTT#..", ".#TTTTT#.", "#TTTTTTT#", ".#DDADD#.", ".#DTADD#.", ".#DTDDD#.", ".#######." },
            new[] { "...###...", "..#DDD#..", "..#DWD#..", "...###...", "..#WWW#..", ".#WWWWW#.", ".#WWWWW#.", "..#####..", "........." },
            new[] { ".........", ".##......", "#TD#####.", ".#DTDDD##", ".#TTTTT#.", "..#####..", "..#S.S#..", "...#.#...", ".#######." },
            new[] { "..#####..", "..#WWWW#.", "..#WWDW#.", "..#WDWW#.", "..#WWDW#.", "..#WDWW#.", "..#WWW##.", "..#####..", "........." },
            new[] { "...###...", "..#SSS#..", "..#S.S#..", ".#######.", ".#DTTTD#.", ".#DT#TD#.", ".#DTTTD#.", ".#######.", "........." }
        };

        private Texture2D mapIconAtlas;

        private struct MapHover
        {
            public Vector2 Pointer;
            public string Label;
            public float Closest;
        }

        private void MakeMapIconAtlas()
        {
            var atlas = new Texture2D(MapIconSize * MapIconArt.Length, MapIconSize, TextureFormat.RGBA32, false);
            atlas.name = "Town map icons";
            atlas.filterMode = FilterMode.Point;
            atlas.wrapMode = TextureWrapMode.Clamp;
            for (int icon = 0; icon < MapIconArt.Length; icon++)
                for (int row = 0; row < MapIconSize; row++)
                    for (int column = 0; column < MapIconSize; column++)
                        atlas.SetPixel(icon * MapIconSize + column, MapIconSize - 1 - row, MapIconColor(MapIconArt[icon][row][column]));
            atlas.Apply(false, true);
            mapIconAtlas = atlas;
        }

        private static Color MapIconColor(char pixel)
        {
            switch (pixel)
            {
                case '#': return MapOutline;
                case 'T': return TimberBrown;
                case 'D': return DustTan;
                case 'A': return Amber;
                case 'W': return Parchment;
                case 'S': return MapStone;
                case 'B': return MapSupply;
                case 'G': return MapGoal;
                default: return Color.clear;
            }
        }

        private void PaintMapIcon(MapIcon icon, Vector2 point, float size)
        {
            if (mapIconAtlas == null)
            {
                MakeMapIconAtlas();
            }
            float tile = 1f / MapIconArt.Length;
            Rect uv = new Rect((int)icon * tile, 0f, tile, 1f);
            point.x = Mathf.Round(point.x);
            point.y = Mathf.Round(point.y);
            GUI.DrawTextureWithTexCoords(new Rect(point.x - size / 2, point.y - size / 2, size, size), mapIconAtlas, uv);
        }

        private void DrawTownMap(Rect box, bool expanded = false)
        {
            FramedPanel(box, PanelInk);
            var goal = CurrentValleyObjective();
            bool showGoal = !ExpansionRules.Complete(saves.State) || !saves.State.electedMayor;
            float top = 36;
            float footer = 32;
            if (expanded)
            {
                top = 80;
                footer = 78;
                GUI.Label(new Rect(box.x + 12, box.y + 6, 320, 27), "Town map", headingStyle);
                if (showGoal)
                {
                    PaintMapIcon(MapIcon.Goal, new Vector2(box.x + 22, box.y + 47), 18);
                    GUI.Label(new Rect(box.x + 37, box.y + 36, box.width - 52, 40), goal.Text, smallStyle);
                }
            }
            else if (Button(new Rect(box.x + 12, box.y + 6, 154, 26), "Town map [N]"))
            {
                mapOpen = true;
            }
            GUI.Label(new Rect(box.xMax - 28, box.y + 6, 20, 26), "N", smallStyle);

            Rect map = new Rect(box.x + 14, box.y + top, box.width - 28, box.height - top - footer);
            DrawMapTerrain(map, expanded);

            var hover = new MapHover { Closest = float.PositiveInfinity };
            if (expanded)
            {
                hover.Pointer = GuiPointer();
            }
            DrawMapWood(map, expanded, ref hover);
            DrawMapBuildings(map, expanded, ref hover);
            DrawMapSites(map, expanded, ref hover);

            Vector2 playerPoint = MiniPoint(map, player.position.x, player.position.z);
            if (showGoal)
            {
                Vector2 objective = MiniPoint(map, goal.X, goal.Z);
                float size = 18;
                if (expanded)
                {
                    size = 30;
                }
                PaintMapIcon(MapIcon.Goal, objective, size);
            }

            float playerSize = 12;
            if (expanded)
            {
                playerSize = 18;
            }
            DrawMapMarker(MapIcon.Player, playerPoint, playerSize, "You", expanded, ref hover);
            DrawMapKey(map, expanded);
            if (expanded && hover.Label != null)
            {
                DrawMapTooltip(map, hover);
            }
        }

        private void DrawMapTerrain(Rect map, bool expanded)
        {
            Panel(map, FadedGreen);
            if (expanded)
            {
                // Plot the actual scene roads, so the map follows changes to the town layout.
                foreach (var road in roads)
                {
                    if (road == null || !road.enabled || !road.gameObject.activeInHierarchy)
                    {
                        continue;
                    }
                    Bounds bounds = road.bounds;
                    Vector2 start = MiniPoint(map, bounds.min.x, bounds.max.z);
                    Vector2 finish = MiniPoint(map, bounds.max.x, bounds.min.z);
                    start = Vector2.Max(start, map.min);
                    finish = Vector2.Min(finish, map.max);
                    if (finish.x > start.x && finish.y > start.y)
                    {
                        Panel(Rect.MinMaxRect(start.x, start.y, finish.x, finish.y), MapRoad);
                    }
                }
            }

            float north = MiniPoint(map, WorldLayout.MinX, WorldLayout.RiverNorth).y;
            float south = MiniPoint(map, WorldLayout.MinX, WorldLayout.RiverSouth).y;
            Panel(new Rect(map.x, north, map.width, south - north), MutedTeal);
            Panel(new Rect(map.x, north, map.width, 1), DustTan);
            Panel(new Rect(map.x, south - 1, map.width, 1), DustTan);
            float bridge = MiniPoint(map, WorldLayout.BridgeX, 0f).x;
            if (saves.State.bridgeRepaired)
            {
                Panel(new Rect(bridge - 3, north, 6, south - north), Amber);
            }
            else
            {
                float end = (south - north) * 0.33f;
                Panel(new Rect(bridge - 3, north, 6, end), TimberBrown);
                Panel(new Rect(bridge - 3, south - end, 6, end), TimberBrown);
            }

            if (!expanded)
            {
                return;
            }
            DrawMapRegion(map, -47, -17, "Forest");
            DrawMapRegion(map, -9, -6, "Main St.");
            DrawMapRegion(map, 6, -39, "Gardens");
            DrawMapRegion(map, 35, 6, "Rail yard");
            DrawMapRegion(map, -7, 64, "North ridge");
        }

        private void DrawMapRegion(Rect map, float x, float z, string label)
        {
            Vector2 point = MiniPoint(map, x, z);
            float left = Mathf.Clamp(point.x - 20, map.x + 2, map.xMax - 108);
            float top = Mathf.Clamp(point.y - 10, map.y + 2, map.yMax - 24);
            GUI.Label(new Rect(left, top, 108, 24), label, smallStyle);
        }

        private void DrawMapWood(Rect map, bool expanded, ref MapHover hover)
        {
            foreach (int id in RemainingWood())
            {
                ResourcePoint wood = WorldLayout.Resources[id];
                Vector2 point = MiniPoint(map, wood.X, wood.Z);
                if (expanded)
                {
                    DrawMapMarker(MapIcon.Wood, point, 10, "Wood bundle", true, ref hover);
                }
                else
                {
                    PaintMapIcon(MapIcon.Wood, point, 6);
                }
            }
        }

        private void DrawMapBuildings(Rect map, bool expanded, ref MapHover hover)
        {
            foreach (BuildingDefinition house in WorldLayout.Buildings)
            {
                Vector2 point = MiniPoint(map, house.X, house.Z);
                MapIcon icon = MapIcon.DamagedHouse;
                string name = house.Name;
                if (house.Id == ShopBuildingId)
                {
                    name = "Mara’s shop";
                }
                string label = name + " (" + house.WoodCost + " wood)";
                if (!house.CanRepair)
                {
                    icon = MapIcon.Locked;
                    label = name + " (closed)";
                }
                else if (ExpansionRules.Repaired(saves.State, house.Id))
                {
                    icon = MapIcon.RestoredHouse;
                    label = name + " (repaired)";
                }

                if (expanded)
                {
                    DrawMapMarker(icon, point, 18, label, true, ref hover);
                }
                else
                {
                    Color shade = DustTan;
                    if (icon == MapIcon.RestoredHouse)
                    {
                        shade = Amber;
                    }

                    if (icon == MapIcon.Locked)
                    {
                        shade = MapStone;
                    }

                    Panel(new Rect(point.x - 2, point.y - 2, 4, 4), shade);
                }
            }
        }

        private void DrawMapSites(Rect map, bool expanded, ref MapHover hover)
        {
            foreach (ValleySite site in ExpansionRules.Supplies)
            {
                if (ExpansionRules.Has(saves.State, site.Id))
                {
                    continue;
                }
                Vector2 point = MiniPoint(map, site.X, site.Z);
                if (expanded)
                {
                    DrawMapMarker(MapIcon.Cache, point, 17, site.Name, true, ref hover);
                }
                else
                {
                    Panel(new Rect(point.x - 2, point.y - 2, 4, 4), MapSupply);
                }
            }
            if (!expanded)
            {
                return;
            }

            foreach (ValleySite site in ExpansionRules.Landmarks)
            {
                if (saves.State.inspectedLandmarkIds.Contains(site.Id))
                {
                    continue;
                }
                DrawMapMarker(MapIcon.Memory, MiniPoint(map, site.X, site.Z), 15, site.Name, true, ref hover);
            }
            Vector2 mine = MiniPoint(map, WorldLayout.MineX, WorldLayout.MineDoorZ + 4);
            DrawMapMarker(MapIcon.Locked, mine, 18, "Sealed mine", true, ref hover);
            if (!saves.State.bridgeRepaired)
            {
                float crossing = (WorldLayout.RiverNorth + WorldLayout.RiverSouth) / 2f;
                DrawMapMarker(MapIcon.Locked, MiniPoint(map, WorldLayout.BridgeX, crossing), 15,
                    "Broken bridge. Talk to Cal.", true, ref hover);
            }
            DrawMapActor(map, arcadeMiner, MapIcon.Arcade, "Eli’s Lucky Minecart", ref hover);
            DrawMapActor(map, bridgeKeeper, MapIcon.Resident, "Cal, bridge keeper", ref hover);
            DrawMapActor(map, maraOutside, MapIcon.Resident, "Mara, shopkeeper", ref hover);
            DrawMapActor(map, lena, MapIcon.Resident, "Lena, caretaker", ref hover);
            DrawMapActor(map, rowan, MapIcon.Resident, "Rowan, surveyor", ref hover);
            DrawMapActor(map, nora, MapIcon.Resident, "Nora, gardener", ref hover);
            DrawMapActor(map, inez, MapIcon.Resident, "Inez, electrician", ref hover);
        }

        private void DrawMapActor(Rect map, Transform actor, MapIcon icon, string name, ref MapHover hover)
        {
            Vector2 point = MiniPoint(map, actor.position.x, actor.position.z);
            DrawMapMarker(icon, point, 16, name, true, ref hover);
        }

        private void DrawMapMarker(MapIcon icon, Vector2 point, float size, string label, bool expanded, ref MapHover hover)
        {
            PaintMapIcon(icon, point, size);
            if (!expanded)
            {
                return;
            }
            float distance = (point - hover.Pointer).sqrMagnitude;
            float radius = size / 2 + 3;
            if (distance > radius * radius || distance > hover.Closest)
            {
                return;
            }
            hover.Closest = distance;
            hover.Label = label;
        }

        private void DrawMapKey(Rect map, bool expanded)
        {
            float x = map.x;
            float y = map.yMax + 7;
            DrawMapKeyEntry(MapIcon.Player, "You", x, y, 55);
            DrawMapKeyEntry(MapIcon.Goal, "Goal", x + 58, y, 60);
            if (!expanded)
            {
                DrawMapKeyEntry(MapIcon.Wood, "Wood", x + 125, y, 70);
                return;
            }
            DrawMapKeyEntry(MapIcon.Wood, "Wood", x + 127, y, 100);
            DrawMapKeyEntry(MapIcon.Cache, "Supplies", x + 241, y, 112);
            DrawMapKeyEntry(MapIcon.Memory, "Memory", x + 362, y, 115);

            y += 22;
            DrawMapKeyEntry(MapIcon.DamagedHouse, "Damaged", x, y, 120);
            DrawMapKeyEntry(MapIcon.RestoredHouse, "Repaired", x + 127, y, 104);
            DrawMapKeyEntry(MapIcon.Resident, "Resident", x + 241, y, 104);
            DrawMapKeyEntry(MapIcon.Arcade, "Arcade", x + 362, y, 110);
            DrawMapKeyEntry(MapIcon.Locked, "Closed", x, y + 22, 110);
            GUI.Label(new Rect(x + 127, y + 22, 290, 22), "Point at a marker for its name.", smallStyle);
        }

        private void DrawMapKeyEntry(MapIcon icon, string label, float x, float y, float width)
        {
            PaintMapIcon(icon, new Vector2(x + 8, y + 9), 15);
            GUI.Label(new Rect(x + 19, y - 2, width - 19, 22), label, smallStyle);
        }

        private void DrawMapTooltip(Rect map, MapHover hover)
        {
            var text = new GUIContent(hover.Label);
            float width = smallStyle.CalcSize(text).x + 22;
            float x = Mathf.Clamp(hover.Pointer.x + 12, map.x + 3, map.xMax - width - 3);
            float y = hover.Pointer.y - 34;
            if (y < map.y + 3)
            {
                y = hover.Pointer.y + 13;
            }
            FramedPanel(new Rect(x, y, width, 28), PanelInk);
            GUI.Label(new Rect(x + 10, y + 2, width - 20, 25), text, smallStyle);
        }
    }
}
