// ============================================================
// Клас: WorldCoast
// Відповідальність: геометрія світу навколо арени (E8-T2) у клітинках тайлмапу: межі води (вистачає на 21:9 при size 16,5) і дві бічні суші
//   («материки») з нерівним берегом — зсув берега для кожного рядка йде випадковим блуканням 0..CoastWiggle (System.Random з seed),
//   тому берег природний, але однаковий при кожній перебудові. IsLand = трава арени або материк. Лише візуал — логіка бою про це не знає.
// Хто викликає / від чого залежить: ArenaTilemapBuilder (вода, трава з краями TerrainEdges), WorldDecorBuilder (піна, декор). ArenaCells. Лише Editor.
// Ключові правила GDD: §Р4 — арена 18×32 у центрі не змінюється; камера size 16,5 (видно ±16,5 по Y і ±29,3 по X на 16:9, ±39 на 21:9).
// ============================================================
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public readonly struct WorldCoast
    {
        public const int HalfWidth = 42;     // клітинок від центру: ±39 видно на 21:9 + запас
        public const int HalfHeight = 19;    // ±16,5 видно + запас
        public const int CoastMin = 12;      // найближча до арени клітинка суші праворуч (ліворуч — дзеркально −13): протока ≥ 3 тайли
        public const int CoastWiggle = 3;    // берег «гуляє» на 0..3 клітинки від CoastMin
        public const int Seed = 20261128;

        private readonly int[] _right;       // зсув берега для рядка (індекс cy + HalfHeight)
        private readonly int[] _left;
        private readonly ArenaCells _arena;

        public int MinX => -HalfWidth;
        public int MaxX => HalfWidth - 1;
        public int MinY => -HalfHeight;
        public int MaxY => HalfHeight - 1;

        public WorldCoast(ArenaCells arena)
        {
            _arena = arena;
            var rng = new System.Random(Seed);
            _right = Walk(rng);
            _left = Walk(rng);
        }

        /// <summary>Перша клітинка суші праворуч від арени в рядку cy.</summary>
        public int RightCoast(int cy)
        {
            return CoastMin + _right[Row(cy)];
        }

        /// <summary>Остання клітинка суші ліворуч від арени в рядку cy (дзеркально: клітинка cx займає [cx; cx + 1)).</summary>
        public int LeftCoast(int cy)
        {
            return -CoastMin - 1 - _left[Row(cy)];
        }

        /// <summary>Бічна суша; за межами світу теж суша, щоб на краю світу не з'являвся берег.</summary>
        public bool IsMainland(int cx, int cy)
        {
            return cx >= RightCoast(cy) || cx <= LeftCoast(cy);
        }

        /// <summary>Трава: арена (без річки) або материк.</summary>
        public bool IsLand(int cx, int cy)
        {
            return _arena.IsGrass(cx, cy) || IsMainland(cx, cy);
        }

        /// <summary>Клітинка суші, у якої хоч один з 8 сусідів — вода (тут ставиться піна).</summary>
        public bool IsShore(int cx, int cy)
        {
            if (!IsLand(cx, cy)) return false;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                if (!IsLand(cx + dx, cy + dy)) return true;
            }
            return false;
        }

        // Рядки поза світом беруть зсув крайнього рядка — берег продовжується прямо.
        private static int Row(int cy)
        {
            return Mathf.Clamp(cy + HalfHeight, 0, 2 * HalfHeight - 1);
        }

        // Випадкове блукання: крок −1 або +1 з імовірністю 1/6 кожен, інакше 0 — довгі рівні ділянки берега й сходинки не більше 1 клітинки.
        private static int[] Walk(System.Random rng)
        {
            var offsets = new int[2 * HalfHeight];
            int value = rng.Next(CoastWiggle + 1);
            for (int i = 0; i < offsets.Length; i++)
            {
                int roll = rng.Next(6);
                int step = roll == 0 ? -1 : (roll == 1 ? 1 : 0);
                value = Mathf.Clamp(value + step, 0, CoastWiggle);
                offsets[i] = value;
            }
            return offsets;
        }
    }
}
