// ============================================================
// Клас: ArenaDecorBuilder
// Відповідальність: розкладає декор (кущі, гриби, камені Deco_01..15, стовпи 16–17) по тайлмапу Decor детерміновано (System.Random із фіксованим seed):
//   не на дорогах (± 1 клітинка), не біля споруд (Чебишев ≤ 2,5), не біля річки; у зонах розміщення гравця — лише пучки трави (Flat_0_4), щоб зони
//   читались світлішими. Розкладає половину гравця і дзеркалить на половину ворога — арена симетрична.
// Хто викликає / від чого залежить: ArenaTilemapBuilder.Build. Читає ArenaConfig (дороги, споруди, зони), ArenaCells, TileAssetBuilder.Get. Лише Editor.
// Ключові правила GDD: §Р4 (симетрична арена, зони x ∈ [lane − 2,5; lane + 2,5], y ∈ [−15; −2]).
// ============================================================
using ArcaneTowers.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ArcaneTowers.Editor
{
    public static class ArenaDecorBuilder
    {
        public const int Seed = 20261108;          // інший seed — інший розклад декору; логіку не зачіпає
        private const float DecoChance = 0.24f;    // ймовірність декорації на вільній клітинці (E8-T9: було 0,07 — середина половин виглядала порожньою)
        private const float TuftChance = 0.18f;    // ймовірність пучка трави в зоні розміщення
        private const int RoadMargin = 1;          // клітинок від колонки дороги
        private const int RiverMargin = 1;         // рядків від річки
        private const float StructureMargin = 2.5f;
        private const int DecoKinds = 15;          // Deco_01..15 (кущі, гриби, камені); E8-T9: стовпи й вказівники 16–17 читались як юніти / хрестик «не можна»

        /// <summary>Заповнює Decor; повертає кількість поставлених тайлів (разом із дзеркальними).</summary>
        public static int Fill(Tilemap decor, ArenaConfig cfg, ArenaCells cells)
        {
            var rng = new System.Random(Seed);
            TileBase tuft = TileAssetBuilder.Get(TileAssetBuilder.FlatName(0, 4));
            int placed = 0;
            for (int cy = cells.MinY; cy < cells.RiverMinRow - RiverMargin; cy++)
            for (int cx = cells.MinX; cx <= cells.MaxX; cx++)
            {
                TileBase tile = Choose(cfg, cx, cy, rng, tuft);
                if (tile == null) continue;
                decor.SetTile(new Vector3Int(cx, cy, 0), tile);
                decor.SetTile(new Vector3Int(-cx - 1, -cy - 1, 0), tile);   // дзеркало відносно центру арени (0; 0)
                placed += 2;
            }
            return placed;
        }

        // Завжди тягнемо випадкове число для вільної клітинки, щоб розклад не залежав від порядку перевірок.
        private static TileBase Choose(ArenaConfig cfg, int cx, int cy, System.Random rng, TileBase tuft)
        {
            if (NearRoad(cfg, cx)) return null;
            var center = new Vector2(cx + 0.5f, cy + 0.5f);
            if (NearStructure(cfg, center)) return null;
            double roll = rng.NextDouble();
            if (cfg.playerLeftDeployZone.Contains(center) || cfg.playerRightDeployZone.Contains(center))
                return roll < TuftChance ? tuft : null;
            if (roll >= DecoChance) return null;
            return TileAssetBuilder.Get(TileAssetBuilder.DecoName(1 + rng.Next(DecoKinds)));
        }

        private static bool NearRoad(ArenaConfig cfg, int cx)
        {
            return Mathf.Abs(cx - ArenaCells.ColumnOf(cfg.leftLaneX)) <= RoadMargin
                || Mathf.Abs(cx - ArenaCells.ColumnOf(cfg.rightLaneX)) <= RoadMargin;
        }

        private static bool NearStructure(ArenaConfig cfg, Vector2 p)
        {
            return Near(p, cfg.playerLeftTower) || Near(p, cfg.playerRightTower) || Near(p, cfg.playerFortress);
        }

        private static bool Near(Vector2 p, Vector2 structure)
        {
            return Mathf.Abs(p.x - structure.x) <= StructureMargin && Mathf.Abs(p.y - structure.y) <= StructureMargin;
        }
    }
}
