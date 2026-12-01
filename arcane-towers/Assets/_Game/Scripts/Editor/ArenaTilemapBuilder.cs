// ============================================================
// Клас: ArenaTilemapBuilder
// Відповідальність: будує візуал арени тайлмапом замість сірих квадратів: Grid «Arena» з Tilemap-ами Water (вода на весь світ WorldCoast —
//   вистачає на 21:9, Ground −10), Ground (трава арени й бічних материків з краями біля води й річки, Ground 0), Roads (піщані дороги 1 тайл
//   по x = ±5,5 і мости 3×2 з трьох прольотів, Ground 1), Decor (ArenaDecorBuilder, шар Decor); далі світ навколо — WorldDecorBuilder (E8-T2:
//   піна, села, дерева, вівці, камені). Тайлмап лише візуальний — річку й мости логіка бере з ArenaConfig.
// Хто викликає / від чого залежить: ArenaBootstrapper.BuildArena. Читає ArenaConfig через ArenaCells і WorldCoast, тайли — TileAssetBuilder.Get,
//   краї — TerrainEdges, світ — WorldDecorBuilder. Лише Editor.
// Ключові правила GDD: §Р4 — 18×32, річка y ∈ [−1; 1], мости/дороги x = ±5,5, міст 3 завширшки.
// ============================================================
using System.Collections.Generic;
using ArcaneTowers.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ArcaneTowers.Editor
{
    public static class ArenaTilemapBuilder
    {
        private const int WaterOrder = -10, GroundOrder = 0, RoadsOrder = 1, DecorOrder = -1;
        private const int SandColumnOffset = 5;    // пісок — правий блок Tilemap_Flat (колонки 5–9)
        private const int BridgeHalfWidth = 1;     // міст 3 тайли: колонка мосту ± 1

        private static readonly Dictionary<string, TileBase> Cache = new Dictionary<string, TileBase>();

        /// <summary>Grid «Arena» з чотирма Tilemap-ами, заповненими за ArenaConfig. Повертає корінь.</summary>
        public static GameObject Build(ArenaConfig cfg)
        {
            Cache.Clear();
            var root = new GameObject("Arena");
            root.AddComponent<Grid>();
            Tilemap water = Layer(root, "Water", SortingLayerNames.Ground, WaterOrder);
            Tilemap ground = Layer(root, "Ground", SortingLayerNames.Ground, GroundOrder);
            Tilemap mainland = Layer(root, "MainlandGround", SortingLayerNames.Ground, GroundOrder);   // E8-T9: материки окремо — приглушений тон
            mainland.color = WorldDecorBuilder.MainlandTint;
            Tilemap roads = Layer(root, "Roads", SortingLayerNames.Ground, RoadsOrder);
            Tilemap decor = Layer(root, "Decor", SortingLayerNames.Decor, DecorOrder);
            var cells = new ArenaCells(cfg);
            var coast = new WorldCoast(cells);
            FillWater(water, coast);
            FillGrass(ground, mainland, coast);
            FillRoad(roads, cells, cfg.leftLaneX);
            FillRoad(roads, cells, cfg.rightLaneX);
            FillBridge(roads, cells, cfg.bridgeLeftX);
            FillBridge(roads, cells, cfg.bridgeRightX);
            ArenaDecorBuilder.Fill(decor, cfg, cells);
            WorldDecorBuilder.Build(root, coast);
            ArenaPropsBuilder.Build(root);   // рецензія v1.2 (раунд 2): дерева й вівця в середній смузі арени
            return root;
        }

        private static Tilemap Layer(GameObject grid, string name, string sortingLayer, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(grid.transform);
            Tilemap map = go.AddComponent<Tilemap>();
            TilemapRenderer renderer = go.AddComponent<TilemapRenderer>();
            renderer.sortingLayerName = sortingLayer;
            renderer.sortingOrder = order;
            return map;
        }

        private static void FillWater(Tilemap water, WorldCoast w)
        {
            TileBase tile = Tile("Water");
            for (int cy = w.MinY; cy <= w.MaxY; cy++)
            for (int cx = w.MinX; cx <= w.MaxX; cx++)
                water.SetTile(new Vector3Int(cx, cy, 0), tile);
        }

        // Трава арени й материків; край там, де сусід — вода (протока, море, річка).
        private static void FillGrass(Tilemap ground, Tilemap mainland, WorldCoast w)
        {
            for (int cy = w.MinY; cy <= w.MaxY; cy++)
            for (int cx = w.MinX; cx <= w.MaxX; cx++)
            {
                if (!w.IsLand(cx, cy)) continue;
                Vector2Int rc = TerrainEdges.Pick(w.IsLand(cx, cy + 1), w.IsLand(cx, cy - 1), w.IsLand(cx - 1, cy), w.IsLand(cx + 1, cy));
                Tilemap target = w.IsMainland(cx, cy) ? mainland : ground;   // E8-T9: материки приглушені — арена «герой» кадру
                target.SetTile(new Vector3Int(cx, cy, 0), Tile(TileAssetBuilder.FlatName(rc.x, rc.y)));
            }
        }

        // Пісок 1 тайл завширшки: вертикальна смужка з заокругленими кінцями біля країв арени й біля річки.
        private static void FillRoad(Tilemap roads, ArenaCells c, float laneX)
        {
            int cx = ArenaCells.ColumnOf(laneX);
            for (int cy = c.MinY; cy <= c.MaxY; cy++)
            {
                if (c.IsRiver(cy)) continue;
                bool up = cy + 1 <= c.MaxY && !c.IsRiver(cy + 1);
                bool down = cy - 1 >= c.MinY && !c.IsRiver(cy - 1);
                Vector2Int rc = TerrainEdges.Pick(up, down, false, false);
                roads.SetTile(new Vector3Int(cx, cy, 0), Tile(TileAssetBuilder.FlatName(rc.x, rc.y + SandColumnOffset)));
            }
        }

        // Міст: три вертикальні прольоти (Bridge_All колонка 0: 1 — верхній кінець, 2 — середина, 3 — нижній кінець) на рядках річки.
        private static void FillBridge(Tilemap roads, ArenaCells c, float bridgeX)
        {
            int center = ArenaCells.ColumnOf(bridgeX);
            for (int cx = center - BridgeHalfWidth; cx <= center + BridgeHalfWidth; cx++)
            for (int cy = c.RiverMinRow; cy <= c.RiverMaxRow; cy++)
            {
                int row = cy == c.RiverMaxRow ? 1 : (cy == c.RiverMinRow ? 3 : 2);
                roads.SetTile(new Vector3Int(cx, cy, 0), Tile(TileAssetBuilder.BridgeName(row, 0)));
            }
        }

        private static TileBase Tile(string name)
        {
            if (!Cache.TryGetValue(name, out TileBase tile))
            {
                tile = TileAssetBuilder.Get(name);
                Cache[name] = tile;
            }
            return tile;
        }
    }
}
