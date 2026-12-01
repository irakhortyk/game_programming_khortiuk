// ============================================================
// Клас: ArenaPropsBuilder
// Відповідальність: великі пропси на самій арені (рецензія v1.2, раунд 2: центр кожної половини був порожньою травою): анімовані дерева й вівця
//   Tiny Swords у середній смузі між зонами розміщення (|x| < PropsHalfWidth) — там юніти не ходять (вони йдуть дорогами) і карти не ставляться.
//   Позиції задано для половини гравця й віддзеркалено відносно центру (0; 0) — арена симетрична. Лише вигляд: нічого не реєструється в
//   UnitRegistry/BattleLoop.
// Хто викликає / від чого залежить: ArenaTilemapBuilder.Build після WorldDecorBuilder. Помічники WorldDecorBuilder (Sprite, Loop, Frames),
//   SpriteLoop, SortingLayerNames. Лише Editor.
// Ключові правила GDD: §Р4 — зони розміщення x ∈ [lane − 2,5; lane + 2,5] (дороги x = ±5,5), тож смуга |x| < 3 вільна.
// ============================================================
using ArcaneTowers.Core;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public static class ArenaPropsBuilder
    {
        private const string Ts = "Assets/ThirdParty/TinySwords_CC0/";
        private const float PropsHalfWidth = 3f;       // межа середньої смуги (тайлів) — перевіряється в Build
        private const float TreeFps = 5f, SheepFps = 8f;
        // Половина гравця (y < 0): дерева між річкою й фортецею, вівця біля річки.
        private static readonly Vector2[] Trees = { new Vector2(-1.7f, -4.4f), new Vector2(1.8f, -6.9f), new Vector2(-1.0f, -9.2f) };
        private static readonly Vector2[] Sheep = { new Vector2(1.1f, -3.2f) };

        /// <summary>Створює корінь «ArenaProps» під arenaRoot; повертає кількість об'єктів (разом із дзеркальними).</summary>
        public static int Build(GameObject arenaRoot)
        {
            var root = new GameObject("ArenaProps");
            root.transform.SetParent(arenaRoot.transform);
            Sprite[] tree = WorldDecorBuilder.Frames(Ts + "Resources/Trees/Tree.png", "Tree", 0);
            Sprite[] sheep = WorldDecorBuilder.Frames(Ts + "Resources/Sheep/HappySheep_Idle.png", "Sheep", 0);
            int n = Place(root.transform, "Tree", tree, Trees, TreeFps);
            n += Place(root.transform, "Sheep", sheep, Sheep, SheepFps);
            return n;
        }

        // Кожна позиція + її дзеркало (−x; −y); фаза анімації різна, щоб дерева не гойдались синхронно.
        private static int Place(Transform parent, string name, Sprite[] frames, Vector2[] points, float fps)
        {
            for (int i = 0; i < points.Length; i++)
            {
                if (Mathf.Abs(points[i].x) >= PropsHalfWidth) throw new System.InvalidOperationException("ArenaPropsBuilder: " + name + " поза середньою смугою");
                foreach (Vector2 p in new[] { points[i], -points[i] })
                {
                    SpriteRenderer sr = WorldDecorBuilder.Sprite(parent, name, frames[0], p, SortingLayerNames.Decor, 0);
                    WorldDecorBuilder.Loop(sr, frames, fps, (i * 0.37f + (p.y > 0f ? 0.5f : 0f)) % 1f);
                }
            }
            return points.Length * 2;
        }
    }
}
