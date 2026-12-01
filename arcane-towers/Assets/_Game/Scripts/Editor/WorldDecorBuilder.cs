// ============================================================
// Клас: WorldDecorBuilder
// Відповідальність: «живий» світ навколо арени (E8-T2): анімована піна вздовж кожного берега (арена, річка, материки), а на бічних материках —
//   села (сині будинки на половині гравця, червоні — на половині ворога), золота копальня, опудало, вівці, дерева, кущі й камені; камені у воді
//   протоки. Розклад детермінований (System.Random з seed), з відстанню між об'єктами. Нічого не реєструється в UnitRegistry/BattleLoop.
// Хто викликає / від чого залежить: ArenaTilemapBuilder.Build після тайлмапу. WorldCoast (суша/вода), SliceConfig-нарізка (Foam, Tree, Sheep,
//   Rocks_0N), SpriteLoop (анімація), SortingLayerNames. Лише Editor.
// Ключові правила GDD: §Р4 — арена й логіка не змінюються; декор лише за межами прямокутника арени.
// ============================================================
using System.Collections.Generic;
using System.Linq;
using ArcaneTowers.Core;
using ArcaneTowers.Vfx;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public static class WorldDecorBuilder
    {
        public const int Seed = 20261128;
        private const string Ts = "Assets/ThirdParty/TinySwords_CC0/";
        private const int FoamOrder = -5, RocksOrder = -4;      // шар Ground: над водою (−10), під травою (0)
        private const int Tries = 400;                          // спроб на один об'єкт при пошуку вільного місця

        private struct Placed { public Vector2 Pos; public float Radius; }

        /// <summary>E8-T9: тон материків (трава й декор) — на ≈35 % темніший і трохи холодніший за арену, щоб увага була на арені.</summary>
        public static readonly Color MainlandTint = new Color(0.62f, 0.65f, 0.72f, 1f);

        /// <summary>Створює корінь «World» під arenaRoot з піною, декором материків і каменями у воді. Повертає кількість об'єктів.</summary>
        public static int Build(GameObject arenaRoot, WorldCoast coast)
        {
            var root = new GameObject("World");
            root.transform.SetParent(arenaRoot.transform);
            var rng = new System.Random(Seed);
            int count = PlaceFoam(Child(root, "Foam"), coast, rng);
            var placed = new List<Placed>();
            Transform land = Child(root, "Mainland");
            foreach (int side in new[] { 1, -1 })
            {
                count += PlaceSide(land, coast, rng, placed, side);
            }
            foreach (SpriteRenderer sr in land.GetComponentsInChildren<SpriteRenderer>())
            {
                sr.color = MainlandTint;
            }
            count += PlaceRocks(Child(root, "Rocks"), coast, rng);
            return count;
        }

        private static int PlaceFoam(Transform parent, WorldCoast coast, System.Random rng)
        {
            Sprite[] frames = Frames(Ts + "Terrain/Water/Foam/Foam.png", "Foam", 0);
            int n = 0;
            for (int cy = coast.MinY; cy <= coast.MaxY; cy++)
            for (int cx = coast.MinX; cx <= coast.MaxX; cx++)
            {
                if (!coast.IsShore(cx, cy)) continue;
                SpriteRenderer sr = Sprite(parent, "Foam", frames[0], new Vector2(cx + 0.5f, cy + 0.5f), SortingLayerNames.Ground, FoamOrder);
                Loop(sr, frames, 8f, (float)rng.NextDouble());
                n++;
            }
            return n;
        }

        // Одна бічна суша: side = +1 праворуч, −1 ліворуч. Порядок — від великих об'єктів до дрібних, щоб великим вистачило місця.
        private static int PlaceSide(Transform parent, WorldCoast coast, System.Random rng, List<Placed> placed, int side)
        {
            int n = 0;
            Sprite blue = Single(Ts + "Factions/Knights/Buildings/House/House_Blue.png");
            Sprite red = Single(Ts + "Factions/Knights/Buildings/House/House_Red.png");
            for (int i = 0; i < 3; i++)
            {
                n += Put(parent, coast, rng, placed, side, "House", blue, 1.6f, 2f, 8f, -11f, -5f) ? 1 : 0;   // село гравця
                n += Put(parent, coast, rng, placed, side, "House", red, 1.6f, 2f, 8f, 5f, 11f) ? 1 : 0;      // село ворога
            }
            Sprite landmark = side > 0 ? Single(Ts + "Resources/Gold Mine/GoldMine_Active.png") : Single(Ts + "Deco/18.png");
            n += Put(parent, coast, rng, placed, side, side > 0 ? "GoldMine" : "Scarecrow", landmark, 2f, 2.5f, 6f, -2f, 2f) ? 1 : 0;
            Sprite[] sheep = Frames(Ts + "Resources/Sheep/HappySheep_Idle.png", "Sheep", 0);
            for (int i = 0; i < 4; i++)
            {
                n += Put(parent, coast, rng, placed, side, "Sheep", sheep, 0.8f, 1.5f, 8f, -6f, 6f, 8f) ? 1 : 0;
            }
            Sprite[] tree = Frames(Ts + "Resources/Trees/Tree.png", "Tree", 0);
            for (int i = 0; i < 38; i++)
            {
                n += Put(parent, coast, rng, placed, side, "Tree", tree, 1.3f, 1f, 30f, -18f, 18f, 5f) ? 1 : 0;
            }
            for (int i = 0; i < 24; i++)
            {
                Sprite deco = Single(Ts + "Deco/" + (1 + rng.Next(15)).ToString("00") + ".png");   // кущі, гриби, камені 64 px
                n += Put(parent, coast, rng, placed, side, "Deco", deco, 0.5f, 1f, 30f, -18f, 18f) ? 1 : 0;
            }
            return n;
        }

        // Шукає місце на суші: x — від берега рядка на [near; far] клітинок, y ∈ [minY; maxY]; усі клітинки в радіусі — суша, не ближче до інших.
        private static bool Put(Transform parent, WorldCoast coast, System.Random rng, List<Placed> placed, int side, string name,
            Sprite sprite, float radius, float near, float far, float minY, float maxY, float fps = 0f)
        {
            return Put(parent, coast, rng, placed, side, name, new[] { sprite }, radius, near, far, minY, maxY, fps);
        }

        private static bool Put(Transform parent, WorldCoast coast, System.Random rng, List<Placed> placed, int side, string name,
            Sprite[] frames, float radius, float near, float far, float minY, float maxY, float fps = 0f)
        {
            for (int t = 0; t < Tries; t++)
            {
                float y = Mathf.Lerp(minY, maxY, (float)rng.NextDouble());
                int cy = Mathf.FloorToInt(y);
                float coastX = side > 0 ? coast.RightCoast(cy) : coast.LeftCoast(cy) + 1;
                float x = coastX + side * Mathf.Lerp(near, far, (float)rng.NextDouble());
                var p = new Vector2(x, y);
                if (!Free(coast, placed, p, radius)) continue;
                placed.Add(new Placed { Pos = p, Radius = radius });
                SpriteRenderer sr = Sprite(parent, name, frames[0], p, SortingLayerNames.Decor, 0);
                sr.flipX = rng.Next(2) == 0 && name != "House" && name != "GoldMine";
                if (frames.Length > 1) Loop(sr, frames, fps, (float)rng.NextDouble());
                return true;
            }
            return false;
        }

        private static bool Free(WorldCoast coast, List<Placed> placed, Vector2 p, float radius)
        {
            int r = Mathf.CeilToInt(radius);
            for (int dy = -r; dy <= r; dy++)
            for (int dx = -r; dx <= r; dx++)
            {
                if (!coast.IsMainland(Mathf.FloorToInt(p.x) + dx, Mathf.FloorToInt(p.y) + dy)) return false;
            }
            return placed.All(o => Vector2.Distance(o.Pos, p) >= o.Radius + radius);
        }

        // Камені у воді: клітинка, навколо якої 5×5 води (протока між ареною й берегом, гирла річки).
        private static int PlaceRocks(Transform parent, WorldCoast coast, System.Random rng)
        {
            int n = 0;
            for (int i = 0; i < 400 && n < 8; i++)
            {
                int cx = rng.Next(coast.MinX, coast.MaxX + 1);
                int cy = rng.Next(-15, 16);
                if (!AllWater(coast, cx, cy, 2)) continue;
                int kind = 1 + rng.Next(4);
                Sprite[] frames = Frames(Ts + "Terrain/Water/Rocks/Rocks_0" + kind + ".png", "Rocks_0" + kind, 0);
                SpriteRenderer sr = Sprite(parent, "Rock", frames[0], new Vector2(cx + 0.5f, cy + 0.5f), SortingLayerNames.Ground, RocksOrder);
                Loop(sr, frames, 6f, (float)rng.NextDouble());
                n++;
            }
            return n;
        }

        private static bool AllWater(WorldCoast coast, int cx, int cy, int r)
        {
            for (int dy = -r; dy <= r; dy++)
            for (int dx = -r; dx <= r; dx++)
            {
                if (coast.IsLand(cx + dx, cy + dy)) return false;
            }
            return true;
        }

        private static Transform Child(GameObject root, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform);
            return go.transform;
        }

        internal static SpriteRenderer Sprite(Transform parent, string name, Sprite sprite, Vector2 pos, string layer, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = layer;
            sr.sortingOrder = order;
            return sr;
        }

        internal static void Loop(SpriteRenderer sr, Sprite[] frames, float fps, float phase)
        {
            sr.gameObject.AddComponent<SpriteLoop>().Setup(frames, fps, phase);
        }

        private static Sprite Single(string path)
        {
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null) throw new System.InvalidOperationException("WorldDecorBuilder: немає спрайта " + path);
            return s;
        }

        // Кадри рядка row нарізаного аркуша ({prefix}_{row}_{col}), по зростанню колонки.
        internal static Sprite[] Frames(string path, string prefix, int row)
        {
            string head = prefix + "_" + row + "_";
            Sprite[] frames = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Where(s => s.name.StartsWith(head))
                .OrderBy(s => int.Parse(s.name.Substring(head.Length))).ToArray();
            if (frames.Length == 0) throw new System.InvalidOperationException("WorldDecorBuilder: немає кадрів " + head + " у " + path + " — Slice All");
            return frames;
        }
    }
}
