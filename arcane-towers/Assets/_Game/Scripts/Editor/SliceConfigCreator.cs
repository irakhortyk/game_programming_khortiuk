// ============================================================
// Клас: SliceConfigCreator
// Відповідальність: створює/оновлює Data/Art/SliceConfig.asset за даними інвентаря E4-T1: Warrior і Archer (Blue, Red),
//   Dead, Explosions, Fire, Foam, Tilemap_Flat, Bridge_All, а з E8-T2 — Tree, HappySheep_Idle, Rocks_01..04 (декор світу), з E8-T9 — Golem_{Blue,Red} — розміри клітинок,
//   pivot-и, назви рядків-анімацій.
//   Єдине місце, де описано зміст аркушів Tiny Swords; ідемпотентно (список перезаписується).
// Хто викликає / від чого залежить: меню Tools → Arcane Towers → Create Slice Config або eval
//   ArcaneTowers.Editor.SliceConfigCreator.CreateOrUpdate(). Лише Editor.
// Ключові правила GDD: §Р9 (pivot юнітів знизу по центру — виміряно (0,5; 0,30), кадри 192×192, тайли 64 px); склад рядків — docs/ASSETS.md.
// ============================================================
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public static class SliceConfigCreator
    {
        private const string Ts = "Assets/ThirdParty/TinySwords_CC0/";
        // Виміряно по кадру (0,0): найнижчі непрозорі пікселі Warrior/Archer — 56–58 px від низу клітинки 192 → 0,30 (тікет пропонував 0,15 —
        // з ним фігура висіла на 0,45 т над точкою логіки). Dead 128: 43 px → 0,34; спільне 0,30 дає різницю < 0,1 т.
        public static readonly Vector2 UnitPivot = new Vector2(0.5f, 0.30f);   // E8-T9: public — StoneGolemBuilder ріже Голема так само
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 TreePivot = new Vector2(0.5f, 0.2f);    // E8-T2: основа стовбура (для сортування по Y)
        private static readonly Vector2 SheepPivot = new Vector2(0.5f, 0.3f);   // E8-T2: копита вівці

        [MenuItem("Tools/Arcane Towers/Create Slice Config")]
        public static void CreateOrUpdateMenu()
        {
            CreateOrUpdate();
        }

        /// <summary>Створює асет, якщо його немає, і перезаписує список аркушів. Повертає конфіг.</summary>
        public static SliceConfig CreateOrUpdate()
        {
            SliceConfig cfg = AssetDatabase.LoadAssetAtPath<SliceConfig>(SliceConfig.AssetPath);
            if (cfg == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/_Game/Data/Art"))
                    AssetDatabase.CreateFolder("Assets/_Game/Data", "Art");
                cfg = ScriptableObject.CreateInstance<SliceConfig>();
                AssetDatabase.CreateAsset(cfg, SliceConfig.AssetPath);
            }
            cfg.entries.Clear();
            foreach (string color in new[] { "Blue", "Red" })
            {
                // Warrior: 6 колонок × 8 рядків; Archer: 8 × 7 (idle/run займають 6 з 8 клітинок — порожні пропускаються).
                cfg.entries.Add(Entry(Ts + "Factions/Knights/Troops/Warrior/" + color + "/Warrior_" + color + ".png", 192, UnitPivot,
                    "Warrior_" + color, "Idle", "Run", "AttackSide1", "AttackSide2", "AttackDown1", "AttackDown2", "AttackUp1", "AttackUp2"));
                cfg.entries.Add(Entry(Ts + "Factions/Knights/Troops/Archer/" + color + "/Archer_" + color + ".png", 192, UnitPivot,
                    "Archer_" + color, "Idle", "Run", "ShootUp", "ShootUpSide", "ShootSide", "ShootDownSide", "ShootDown"));
                // Списник — похідний аркуш гобліна з факелом (SpearmanSheetBuilder): 7 × 5, рядки як у Torch.
                cfg.entries.Add(Entry(SpearmanSheetBuilder.SheetPath(color), 192, UnitPivot,
                    "Spearman_" + color, "Idle", "Run", "AttackSide", "AttackDown", "AttackUp"));
                // E8-T9: кам'яний Голем — похідний аркуш Воїна (StoneGolemBuilder), ті самі рядки.
                cfg.entries.Add(Entry(StoneGolemBuilder.SheetPath(color), 192, UnitPivot,
                    "Golem_" + color, "Idle", "Run", "AttackSide1", "AttackSide2", "AttackDown1", "AttackDown2", "AttackUp1", "AttackUp2"));
            }
            cfg.entries.Add(Entry(Ts + "Factions/Knights/Troops/Dead/Dead.png", 128, UnitPivot, "Dead", "Dead1", "Dead2"));
            cfg.entries.Add(Entry(Ts + "Effects/Explosion/Explosions.png", 192, Center, "Explosion", "Explosion"));
            cfg.entries.Add(Entry(Ts + "Effects/Fire/Fire.png", 128, Center, "Fire", "Fire"));
            cfg.entries.Add(Entry(Ts + "Terrain/Water/Foam/Foam.png", 192, Center, "Foam", "Foam"));
            cfg.entries.Add(Entry(Ts + "Terrain/Ground/Tilemap_Flat.png", 64, Center, "Flat"));   // статичні тайли: без рядків-анімацій
            cfg.entries.Add(Entry(Ts + "Terrain/Bridge/Bridge_All.png", 64, Center, "Bridge"));
            cfg.entries.Add(Entry(Ts + "Factions/Knights/Troops/Archer/Arrow/Arrow.png", 64, Center, "Arrow"));   // 2 кадри стріли (дивиться праворуч), E4-T7
            // E8-T2: декор світу навколо арени — дерево (рядок 0 — гойдання), вівця, камені у воді (по 8 кадрів).
            cfg.entries.Add(Entry(Ts + "Resources/Trees/Tree.png", 192, TreePivot, "Tree", "Idle", "Hit", "Stump"));
            cfg.entries.Add(Entry(Ts + "Resources/Sheep/HappySheep_Idle.png", 128, SheepPivot, "Sheep", "Idle"));
            for (int i = 1; i <= 4; i++)
                cfg.entries.Add(Entry(Ts + "Terrain/Water/Rocks/Rocks_0" + i + ".png", 128, Center, "Rocks_0" + i, "Idle"));
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
            Debug.Log("SliceConfig: " + cfg.entries.Count + " аркушів → " + SliceConfig.AssetPath);
            return cfg;
        }

        private static SliceEntry Entry(string path, int cell, Vector2 pivot, string prefix, params string[] rowAnims)
        {
            var e = new SliceEntry { path = path, cellW = cell, cellH = cell, pivot = pivot, prefix = prefix };
            for (int i = 0; i < rowAnims.Length; i++)
                e.rows.Add(new SliceRow { rowIndex = i, animName = rowAnims[i] });
            return e;
        }
    }
}
