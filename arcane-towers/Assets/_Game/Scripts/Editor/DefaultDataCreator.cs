// ============================================================
// Клас: DefaultDataCreator
// Відповідальність: створює або оновлює стартові ScriptableObject-асети (4 війська, 2 заклинання, 6 карт, 2 колоди, Tower, Fortress, ArenaConfig, MatchRules, 3 профілі ШІ) —
//   єдине місце з цифрами балансу в коді. Жодного спецкоду під тип війська: поведінку задають лише kind/targets/isRanged.
// Хто викликає / від чого залежить: меню Tools → Arcane Towers → Create Default Data або агент через eval ArcaneTowers.Editor.DefaultDataCreator.CreateAll(). Лише Editor.
// Ключові правила GDD: §Р4 (арена), §Р5 (цілі), §Р6 (стартовий баланс: Воїн 3/900/100/1,2/0,8/5,5/1,0; Лучник 3/260/55/1,0/5,0/5,5/1,0 ×2; Голем 5/3000/160/1,5/0,9/7,0/0,6;
//   Дрон 4/380/75/1,0/2,0/5,5/1,5 Air; Вогняна куля 4: 350, радіус 2,5, спорудам ×0,4, затримка 0,6; Лікування 3: +350, радіус 3,0).
//   Після тюнінгу E6-T2/E6-B1 (docs/BALANCE.md): Лучник шкода 55 → 50, Вогняна куля спорудам ×0,4 → ×0,25 — тут і в .asset однакові цифри,
//   енергія (max 10, старт 5, 0,5/с → 1/с зі 180-ї с), матч 240 с.
//   bodyRadius у GDD немає: Воїн 0,35, Лучник 0,30, Голем 0,70, Дрон 0,35, Башта 0,75, Фортеця 1,0. Швидкість снарядів: Лучник 12, Дрон 9 т/с. Розкид Лучників 0,6.
// ============================================================
using System.Collections.Generic;
using ArcaneTowers.AI;
using ArcaneTowers.Buildings;
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.Match;
using ArcaneTowers.Units;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public static class DefaultDataCreator
    {
        private const string DataRoot = "Assets/_Game/Data";
        private const TargetMask All = TargetMask.Ground | TargetMask.Air | TargetMask.Building;

        /// <summary>Створює всі стартові асети. Ідемпотентно: наявні асети перезаписуються цифрами з GDD.</summary>
        [MenuItem("Tools/Arcane Towers/Create Default Data")]
        public static void CreateAll()
        {
            CreateCardsAndDecks();
            Structure("Tower", "Башта", false, 1500f, 90f, 0.8f, 7.5f, 0.75f, "Tower", 0.8f);        // спрайт 128×256 → 1,6×3,2 т
            Structure("Fortress", "Фортеця", true, 3000f, 110f, 1.0f, 7.0f, 1.0f, "Castle", 0.75f);   // спрайт 320×256 → 3,75×3 т
            CreateArena();
            CreateRules();
            Profile("Easy", "Легко", 2.0f, 1.5f, 0.6f, 0.3f, 1f, false);     // RandomBrain; ваги не використовуються
            Profile("Normal", "Нормально", 1.0f, 0.7f, 0.25f, 1f, 1f, true);
            Profile("Hard", "Складно", 0.5f, 0.2f, 0.05f, 1.3f, 0f, true);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("DefaultDataCreator: 4 війська, 2 заклинання, 6 карт, 2 колоди, Tower, Fortress, ArenaConfig, MatchRules, AI/{Easy,Normal,Hard} створено/оновлено.");
        }

        // §Р6. Unit: kind, hp, damage, interval, attackRange, sightRange, speed, bodyRadius, targets, projectileSpeed (0 = melee).
        // Spell: effect, radius, delay, damage, buildingMultiplier, heal. Card: cost, unit, spawnCount, spawnSpread, spell.
        private static void CreateCardsAndDecks()
        {
            UnitData warrior = Unit("Warrior", "Воїн", TargetKind.Ground, 900f, 100f, 1.2f, 0.8f, 5.5f, 1.0f, 0.35f, TargetMask.Ground | TargetMask.Building, 0f);
            UnitData archer = Unit("Archer", "Лучник", TargetKind.Ground, 260f, 50f, 1.0f, 5.0f, 5.5f, 1.0f, 0.30f, All, 12f);   // E6-T2: шкода 55 → 50
            UnitData golem = Unit("Golem", "Голем", TargetKind.Ground, 3000f, 160f, 1.5f, 0.9f, 7.0f, 0.6f, 0.70f, TargetMask.Building, 0f);
            UnitData drone = Unit("Drone", "Дрон", TargetKind.Air, 380f, 75f, 1.0f, 2.0f, 5.5f, 1.5f, 0.35f, All, 9f);
            Visual(warrior, 1.2f, 0f, Color.white, Color.white);                                     // E4-T6: синя/червона фракції паку; E8-T6: ×1,2 — читається на 1080p
            Visual(archer, 1.1f, 0f, Color.white, Color.white);
            Visual(golem, 2.0f, 0f, Color.white, Color.white);                                       // E8-T9: кам'яний аркуш (StoneGolemBuilder) — tint не потрібен; темний 0,55–0,72 виділявся плямою
            Visual(drone, 0.95f, 0.7f, Color.white, Color.white);                                    // E8-T9: синій і червоний піксельний Дрон — окремі PNG, tint не потрібен
            SpellData fireball = Spell("Fireball", SpellEffect.Damage, 2.5f, 0.6f, 350f, 0.25f, 0f);   // E6-T2: спорудам ×0,4 → ×0,25
            SpellData heal = Spell("Heal", SpellEffect.Heal, 3.0f, 0f, 0f, 0f, 350f);
            CardData[] cards =
            {
                Card("Warrior", "warrior", "Воїн", 3, warrior, 1, 0f, null),
                Card("Archer", "archer", "Лучник", 3, archer, 2, 0.6f, null),
                Card("Golem", "golem", "Голем", 5, golem, 1, 0f, null),
                Card("Drone", "drone", "Дрон", 4, drone, 1, 0f, null),
                Card("Fireball", "fireball", "Вогняна куля", 4, null, 0, 0f, fireball),
                Card("Heal", "heal", "Лікування", 3, null, 0, 0f, heal)
            };
            Deck("PlayerDeck", cards);
            Deck("EnemyDeck", cards);
        }

        private static UnitData Unit(string file, string displayName, TargetKind kind, float hp, float damage, float interval, float attackRange,
            float sightRange, float speed, float bodyRadius, TargetMask targets, float projectileSpeed)
        {
            UnitData d = LoadOrCreate<UnitData>(DataRoot + "/Units/" + file + ".asset");
            d.displayName = displayName;
            d.kind = kind;
            d.maxHp = hp;
            d.damage = damage;
            d.attackInterval = interval;
            d.attackRange = attackRange;
            d.sightRange = sightRange;
            d.moveSpeed = speed;
            d.bodyRadius = bodyRadius;
            d.targets = targets;
            d.isRanged = projectileSpeed > 0f;
            d.projectileSpeed = projectileSpeed;
            // visualPrefabPlayer/Enemy не чіпаємо: їх ставить UnitPrefabBuilder (E4-T3).
            EditorUtility.SetDirty(d);
            return d;
        }

        // Параметри вигляду юніта (E4-T6); префаби ставить UnitPrefabBuilder і тут не чіпаються.
        private static void Visual(UnitData d, float scale, float height, Color tintPlayer, Color tintEnemy)
        {
            d.visualScale = scale;
            d.visualHeight = height;
            d.tintPlayer = tintPlayer;
            d.tintEnemy = tintEnemy;
            EditorUtility.SetDirty(d);
        }

        private static SpellData Spell(string file, SpellEffect effect, float radius, float delay, float damage, float buildingMultiplier, float heal)
        {
            SpellData s = LoadOrCreate<SpellData>(DataRoot + "/Spells/" + file + ".asset");
            s.effect = effect;
            s.radius = radius;
            s.delay = delay;
            s.damage = damage;
            s.buildingDamageMultiplier = buildingMultiplier;
            s.heal = heal;
            EditorUtility.SetDirty(s);
            return s;
        }

        private static CardData Card(string file, string cardId, string displayName, int cost, UnitData unit, int spawnCount, float spawnSpread, SpellData spell)
        {
            CardData c = LoadOrCreate<CardData>(DataRoot + "/Cards/" + file + ".asset");
            c.cardId = cardId;
            c.displayName = displayName;
            c.cost = cost;
            c.icon = null;
            c.kind = spell == null ? CardKind.Troop : CardKind.Spell;
            c.unit = unit;
            c.spawnCount = spawnCount;
            c.spawnSpread = spawnSpread;
            c.spell = spell;
            EditorUtility.SetDirty(c);
            return c;
        }

        private static void Deck(string file, CardData[] cards)
        {
            DeckData d = LoadOrCreate<DeckData>(DataRoot + "/Decks/" + file + ".asset");
            d.cards = new List<CardData>(cards);
            EditorUtility.SetDirty(d);
        }

        private static void Structure(string file, string displayName, bool isFortress, float hp, float damage, float interval, float range, float bodyRadius,
            string building, float visualScale)
        {
            TowerData d = LoadOrCreate<TowerData>(DataRoot + "/Towers/" + file + ".asset");
            d.displayName = displayName;
            d.isFortress = isFortress;
            d.maxHp = hp;
            d.damage = damage;
            d.attackInterval = interval;
            d.attackRange = range;
            d.bodyRadius = bodyRadius;
            d.targets = TargetMask.Ground | TargetMask.Air;
            d.spritePlayer = BuildingSprite(building, "Blue");      // E4-T5: Tiny Swords Factions/Knights/Buildings
            d.spriteEnemy = BuildingSprite(building, "Red");
            d.spriteDestroyed = BuildingSprite(building, "Destroyed");
            d.visualScale = visualScale;
            EditorUtility.SetDirty(d);
        }

        private static Sprite BuildingSprite(string building, string variant)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>("Assets/ThirdParty/TinySwords_CC0/Factions/Knights/Buildings/" + building + "/" + building + "_" + variant + ".png");
        }

        private static void CreateArena()
        {
            ArenaConfig a = LoadOrCreate<ArenaConfig>(DataRoot + "/ArenaConfig.asset");
            a.width = 18f;                                     // x ∈ [−9; 9]
            a.height = 32f;                                    // y ∈ [−16; 16]
            a.riverMinY = -1f;
            a.riverMaxY = 1f;
            a.bridgeLeftX = -5.5f;
            a.bridgeRightX = 5.5f;
            a.leftLaneX = -5.5f;
            a.rightLaneX = 5.5f;
            a.playerLeftTower = new Vector2(-5.5f, -9.5f);
            a.playerRightTower = new Vector2(5.5f, -9.5f);
            a.playerFortress = new Vector2(0f, -13f);
            a.playerLeftDeployZone = new Rect(-8f, -15f, 5f, 13f);   // x ∈ [−8; −3], y ∈ [−15; −2]
            a.playerRightDeployZone = new Rect(3f, -15f, 5f, 13f);   // x ∈ [3; 8],   y ∈ [−15; −2]
            a.showDebug = false;   // E6-T4: dev-панель і лог ШІ вимкнено; для налагодження увімкнути в ArenaConfig.asset
            EditorUtility.SetDirty(a);
        }

        private static void CreateRules()
        {
            MatchRulesData r = LoadOrCreate<MatchRulesData>(DataRoot + "/MatchRules.asset");
            r.matchDuration = 240f;        // 4:00
            r.doubleRateAt = 180f;         // остання хвилина — подвійна швидкість
            r.energyStart = 5f;
            r.energyMax = 10f;
            r.energyRateNormal = 0.5f;     // +1 за 2 с
            r.energyRateFast = 1f;         // +1 за 1 с
            EditorUtility.SetDirty(r);
        }

        // E8-T5: підпис рівня під кнопкою меню — словами те, що задають цифри профілю.
        private static string Tagline(string file)
        {
            return file == "Easy" ? "думає повільно" : file == "Hard" ? "швидкий і точний" : "збалансований";
        }

        // Рівень = набір цифр: interval/delay/noise — темп і «людяність», weight — усі 4 ваги евристик, reserve — енергія, яку ШІ тримає про запас.
        private static void Profile(string file, string displayName, float interval, float delay, float noise, float weight, float reserve, bool useScoreBrain)
        {
            AIProfile p = LoadOrCreate<AIProfile>(DataRoot + "/AI/" + file + ".asset");
            p.displayName = displayName;
            p.tagline = Tagline(file);   // E8-T5: підпис у меню
            p.thinkInterval = interval;
            p.reactionDelay = delay;
            p.randomNoise = noise;
            p.seed = 0;
            p.useScoreBrain = useScoreBrain;
            p.defenseWeight = weight;
            p.attackWeakLaneWeight = weight;
            p.saveForBigCardWeight = weight;
            p.spellClusterWeight = weight;
            p.minClusterCountForSpell = 3;
            p.minEnergyReserve = reserve;
            p.threatRadius = 8f;
            p.bigCardCost = 5;
            p.siegeBonus = weight;      // E6-B1: Голем в атаці × (1 + вага)
            p.minHealCount = 2;         // E6-B1: лікувати лише ≥ 2 поранених
            EditorUtility.SetDirty(p);
        }

        // Повертає наявний асет або створює новий за шляхом (папка вже має існувати).
        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                return asset;
            }
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
