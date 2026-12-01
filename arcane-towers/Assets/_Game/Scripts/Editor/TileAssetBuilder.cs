// ============================================================
// Клас: TileAssetBuilder
// Відповідальність: створює Tile-асети (Art/Tiles/<name>.asset) з нарізаних спрайтів Tiny Swords: Flat_r_c (34, трава + пісок з краями),
//   Bridge_r_c (10), Water, Deco_01..18. Прості Tile без коллайдера; краї обирає код (TerrainEdges), RuleTile не використовуємо — простіше пояснити.
//   Ідемпотентно: наявний асет оновлюється на місці.
// Хто викликає / від чого залежить: ArenaBootstrapper.BuildArena (перед тайлмапом) або меню Tools → Arcane Towers → Build Tiles; Get(name) читають
//   ArenaTilemapBuilder/ArenaDecorBuilder. Імена спрайтів — за SliceConfig.SpriteName. Лише Editor.
// Ключові правила GDD: §Р7 (тайли Tiny Swords 64 px), §Р4.
// ============================================================
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ArcaneTowers.Editor
{
    public static class TileAssetBuilder
    {
        public const string TilesRoot = "Assets/_Game/Art/Tiles";
        public const int DecoCount = 18;
        private const string Ts = "Assets/ThirdParty/TinySwords_CC0/";
        private const string FlatSheet = Ts + "Terrain/Ground/Tilemap_Flat.png";
        private const string BridgeSheet = Ts + "Terrain/Bridge/Bridge_All.png";
        private const string WaterSprite = Ts + "Terrain/Water/Water.png";
        private const string DecoFolder = Ts + "Deco/";

        [MenuItem("Tools/Arcane Towers/Build Tiles")]
        public static void BuildAllMenu()
        {
            Debug.Log("TileAssetBuilder: " + BuildAll() + " тайлів у " + TilesRoot);
        }

        /// <summary>Tile на кожен спрайт Tilemap_Flat і Bridge_All, Water та 18 декорацій. Повертає кількість.</summary>
        public static int BuildAll()
        {
            UnitAnimationGenerator.EnsureFolder(TilesRoot);
            int n = 0;
            foreach (Sprite s in Sheet(FlatSheet)) { Tile(s.name, s); n++; }
            foreach (Sprite s in Sheet(BridgeSheet)) { Tile(s.name, s); n++; }
            Tile("Water", AssetDatabase.LoadAssetAtPath<Sprite>(WaterSprite));
            n++;
            for (int i = 1; i <= DecoCount; i++)
            {
                Tile(DecoName(i), AssetDatabase.LoadAssetAtPath<Sprite>(DecoFolder + i.ToString("00") + ".png"));
                n++;
            }
            AssetDatabase.SaveAssets();
            return n;
        }

        public static string FlatName(int row, int col)
        {
            return SliceConfig.SpriteName("Flat", row, col);
        }

        public static string BridgeName(int row, int col)
        {
            return SliceConfig.SpriteName("Bridge", row, col);
        }

        public static string DecoName(int index)
        {
            return "Deco_" + index.ToString("00");
        }

        /// <summary>Tile за іменем; виняток, якщо асета немає (спершу Build Tiles).</summary>
        public static Tile Get(string name)
        {
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(TilesRoot + "/" + name + ".asset");
            if (tile == null) throw new InvalidOperationException("Немає тайла " + name + " — Tools → Arcane Towers → Build Tiles");
            return tile;
        }

        private static Tile Tile(string name, Sprite sprite)
        {
            if (sprite == null) throw new InvalidOperationException("Немає спрайта для тайла " + name);
            string path = TilesRoot + "/" + name + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, path);
            }
            tile.sprite = sprite;
            tile.color = Color.white;
            tile.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.None;   // тайлмап лише візуальний (§Р4: логіка — з ArenaConfig)
            EditorUtility.SetDirty(tile);
            return tile;
        }

        private static IEnumerable<Sprite> Sheet(string path)
        {
            foreach (UnityEngine.Object o in AssetDatabase.LoadAllAssetRepresentationsAtPath(path))
                if (o is Sprite s) yield return s;
        }
    }
}
