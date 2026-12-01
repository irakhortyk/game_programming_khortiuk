// ============================================================
// Клас: TerrainEdges
// Відповідальність: чиста функція вибору тайла рельєфу Tiny Swords за чотирма сусідами (вгору/вниз/ліворуч/праворуч): блок 4×5 у Tilemap_Flat —
//   3×3 «пляма» з краями (рядки 0–2, колонки 0–2), вертикальна смужка (колонка 3: верх/середина/низ), горизонтальна смужка (рядок 3: лівий/середина/правий),
//   одиночний тайл (3,3). Повертає (рядок, колонка) для трави; пісок — та сама сітка зі зсувом колонки +5.
// Хто викликає / від чого залежить: ArenaTilemapBuilder (трава з краями біля води/річки, піщані дороги). Без Unity-залежностей, крім Vector2Int. TerrainEdgesTests.
// Ключові правила GDD: §Р4 (арена 18×32, тайли 64 px = 1 юніт).
// ============================================================
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public static class TerrainEdges
    {
        /// <summary>(рядок, колонка) тайла в блоці Tilemap_Flat для клітинки, у якої є/немає сусідів того ж рельєфу з чотирьох боків.</summary>
        public static Vector2Int Pick(bool up, bool down, bool left, bool right)
        {
            if (!left && !right)
            {
                // Вертикальна смужка (колонка 3) або одиночний тайл.
                if (!up && !down) return new Vector2Int(3, 3);
                if (!up) return new Vector2Int(0, 3);
                if (!down) return new Vector2Int(2, 3);
                return new Vector2Int(1, 3);
            }
            if (!up && !down)
            {
                // Горизонтальна смужка (рядок 3).
                if (!left) return new Vector2Int(3, 0);
                if (!right) return new Vector2Int(3, 2);
                return new Vector2Int(3, 1);
            }
            int row = !up ? 0 : (!down ? 2 : 1);      // верхній край / нижній край / середина
            int col = !left ? 0 : (!right ? 2 : 1);   // лівий край / правий край / середина
            return new Vector2Int(row, col);
        }
    }
}
