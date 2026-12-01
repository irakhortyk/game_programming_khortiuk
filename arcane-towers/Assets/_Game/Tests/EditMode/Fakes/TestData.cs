// ============================================================
// Клас: TestData
// Відповідальність: фабрика тестових ScriptableObject-ів і спрайта з цифрами GDD (як у DefaultDataCreator, але без .asset-файлів): ArenaConfig із зонами,
//   TowerData, Воїн, Лучник, Вогняна куля, карти, правила матчу, профіль ШІ (ваги 1, шум 0), спрайт 1×1.
// Хто викликає / від чого залежить: TestArena.Build, GameManagerTests, CardPlayServiceTests, DeployRulesTests. Створені об'єкти знищує той, хто створив.
// Ключові правила GDD: §Р4 (зони x ∈ [lane − 2,5; lane + 2,5], y ∈ [−15; −2]), §Р6, енергія 5/10, 0,5 → 1/с зі 180-ї с.
// ============================================================
using ArcaneTowers.AI;
using ArcaneTowers.Buildings;
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.Match;
using ArcaneTowers.Units;
using UnityEngine;

namespace ArcaneTowers.Tests.Fakes
{
    public static class TestData
    {
        public const float LaneX = 5.5f;

        public static ArenaConfig MakeConfig()
        {
            ArenaConfig c = ScriptableObject.CreateInstance<ArenaConfig>();
            c.width = 18f;
            c.height = 32f;
            c.riverMinY = -1f;
            c.riverMaxY = 1f;
            c.bridgeLeftX = -LaneX;
            c.bridgeRightX = LaneX;
            c.leftLaneX = -LaneX;
            c.rightLaneX = LaneX;
            c.playerLeftTower = new Vector2(-LaneX, -9.5f);
            c.playerRightTower = new Vector2(LaneX, -9.5f);
            c.playerFortress = new Vector2(0f, -13f);
            c.playerLeftDeployZone = new Rect(-8f, -15f, 5f, 13f);
            c.playerRightDeployZone = new Rect(3f, -15f, 5f, 13f);
            return c;
        }

        public static TowerData MakeTowerData(bool fortress, float hp, float dmg, float interval, float range, float radius)
        {
            TowerData d = ScriptableObject.CreateInstance<TowerData>();
            d.isFortress = fortress;
            d.maxHp = hp;
            d.damage = dmg;
            d.attackInterval = interval;
            d.attackRange = range;
            d.bodyRadius = radius;
            d.targets = TargetMask.Ground | TargetMask.Air;
            return d;
        }

        public static UnitData MakeWarriorData()
        {
            UnitData d = ScriptableObject.CreateInstance<UnitData>();
            d.displayName = "Warrior";
            d.kind = TargetKind.Ground;
            d.maxHp = 900f;
            d.damage = 100f;
            d.attackInterval = 1.2f;
            d.attackRange = 0.8f;
            d.sightRange = 5.5f;
            d.moveSpeed = 1.0f;
            d.bodyRadius = 0.35f;
            d.targets = TargetMask.Ground | TargetMask.Building;
            return d;
        }

        /// <summary>Лучник: усі цілі, дальній бій 5,0.</summary>
        public static UnitData MakeArcherData()
        {
            UnitData d = ScriptableObject.CreateInstance<UnitData>();
            d.displayName = "Archer";
            d.kind = TargetKind.Ground;
            d.maxHp = 260f;
            d.damage = 55f;
            d.attackInterval = 1.0f;
            d.attackRange = 5.0f;
            d.sightRange = 5.5f;
            d.moveSpeed = 1.0f;
            d.bodyRadius = 0.3f;
            d.targets = TargetMask.Ground | TargetMask.Air | TargetMask.Building;
            d.isRanged = true;
            d.projectileSpeed = 12f;
            return d;
        }

        /// <summary>Профіль ШІ без шуму й затримки, усі ваги 1 (кластер від 3, резерв 0, радіус загрози 8, дорога карта від 5).</summary>
        public static AIProfile MakeProfile()
        {
            AIProfile p = ScriptableObject.CreateInstance<AIProfile>();
            p.displayName = "Test";
            p.thinkInterval = 1f;
            p.reactionDelay = 0f;
            p.randomNoise = 0f;
            p.defenseWeight = 1f;
            p.attackWeakLaneWeight = 1f;
            p.saveForBigCardWeight = 1f;
            p.spellClusterWeight = 1f;
            p.minClusterCountForSpell = 3;
            p.minEnergyReserve = 0f;
            p.threatRadius = 8f;
            p.bigCardCost = 5;
            p.siegeBonus = 1f;        // як Normal (E6-B1)
            p.minHealCount = 2;
            return p;
        }

        public static SpellData MakeFireball()
        {
            SpellData s = ScriptableObject.CreateInstance<SpellData>();
            s.effect = SpellEffect.Damage;
            s.radius = 2.5f;
            s.delay = 0.6f;
            s.damage = 350f;
            s.buildingDamageMultiplier = 0.4f;
            return s;
        }

        public static SpellData MakeHeal()
        {
            SpellData s = ScriptableObject.CreateInstance<SpellData>();
            s.effect = SpellEffect.Heal;
            s.radius = 3f;
            s.heal = 350f;
            return s;
        }

        /// <summary>Карта: unit != null → Troop (1 юніт), інакше Spell.</summary>
        public static CardData MakeCard(string id, int cost, UnitData unit, SpellData spell)
        {
            CardData c = ScriptableObject.CreateInstance<CardData>();
            c.cardId = id;
            c.displayName = id;
            c.cost = cost;
            c.kind = unit != null ? CardKind.Troop : CardKind.Spell;
            c.unit = unit;
            c.spawnCount = unit != null ? 1 : 0;
            c.spell = spell;
            return c;
        }

        public static MatchRulesData MakeRules(float energyStart)
        {
            MatchRulesData r = ScriptableObject.CreateInstance<MatchRulesData>();
            r.matchDuration = 240f;
            r.doubleRateAt = 180f;
            r.energyStart = energyStart;
            r.energyMax = 10f;
            r.energyRateNormal = 0.5f;
            r.energyRateFast = 1f;
            return r;
        }

        /// <summary>Білий спрайт 4×4 px з pixelsPerUnit 4 → 1×1 world unit (як Square у сцені).</summary>
        public static Sprite MakeSprite(out Texture2D texture)
        {
            texture = new Texture2D(4, 4);
            return Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
        }
    }
}
