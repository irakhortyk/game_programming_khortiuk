// ============================================================
// Клас: ArenaCells
// Відповідальність: переводить розміри арени з ArenaConfig у клітинки тайлмапу (клітинка (cx, cy) = світ [cx; cx+1) × [cy; cy+1), центр арени — (0; 0)):
//   межі арени, рядки річки, колонка дороги для x дороги. Відповідає на запитання «ця клітинка всередині / річка / трава?».
// Хто викликає / від чого залежить: ArenaTilemapBuilder, ArenaDecorBuilder; ArenaCellsTests. Лише Editor, без стану сцени.
// Ключові правила GDD: §Р4 — 18×32 → cx ∈ [−9; 8], cy ∈ [−16; 15]; річка y ∈ [−1; 1) → рядки −1 і 0; дороги x = ±5,5 → колонки −6 і 5.
// ============================================================
using ArcaneTowers.Core;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public readonly struct ArenaCells
    {
        public readonly int MinX, MaxX, MinY, MaxY;          // включно
        public readonly int RiverMinRow, RiverMaxRow;        // включно

        public ArenaCells(ArenaConfig cfg)
        {
            MinX = Mathf.RoundToInt(-cfg.HalfWidth);
            MaxX = MinX + Mathf.RoundToInt(cfg.width) - 1;
            MinY = Mathf.RoundToInt(-cfg.HalfHeight);
            MaxY = MinY + Mathf.RoundToInt(cfg.height) - 1;
            RiverMinRow = Mathf.RoundToInt(cfg.riverMinY);
            RiverMaxRow = Mathf.RoundToInt(cfg.riverMaxY) - 1;
        }

        /// <summary>Колонка клітинки, що містить x дороги/мосту (5,5 → 5; −5,5 → −6).</summary>
        public static int ColumnOf(float x)
        {
            return Mathf.FloorToInt(x);
        }

        public bool Inside(int cx, int cy)
        {
            return cx >= MinX && cx <= MaxX && cy >= MinY && cy <= MaxY;
        }

        public bool IsRiver(int cy)
        {
            return cy >= RiverMinRow && cy <= RiverMaxRow;
        }

        /// <summary>Трава — усе всередині арени, крім річки (дороги лежать поверх трави окремим шаром).</summary>
        public bool IsGrass(int cx, int cy)
        {
            return Inside(cx, cy) && !IsRiver(cy);
        }
    }
}
