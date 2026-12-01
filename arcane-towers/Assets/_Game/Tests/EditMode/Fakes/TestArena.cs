// ============================================================
// Клас: TestArena
// Відповідальність: збирає в EditMode мінімальну арену для тестів: BattleLoop, ArenaConfig, 2 дороги з waypoint-ами, 6 башт (Init), ArenaContext,
//   UnitFactory зі спрайтом 1×1 і SpellCaster, дані Воїна/Вогняної кулі, 6 карт (3 Воїни + 3 кулі) і DeckData. Цифри — з TestData.
// Хто викликає / від чого залежить: UnitTests, ArenaContextTests, UnitCombatTests, SpellTests, GameManagerTests, CardPlayServiceTests.
//   Destroy() прибирає все (юніти спавняться під Root) і чистить статику.
// Ключові правила GDD: §Р4, §Р6.
// ============================================================
using System.Collections.Generic;
using ArcaneTowers.Buildings;
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.Units;
using UnityEngine;

namespace ArcaneTowers.Tests.Fakes
{
    public class TestArena
    {
        public const float LaneX = TestData.LaneX;
        public const float TowerY = 9.5f;
        public const float FortressY = 13f;
        public static readonly float[] WaypointY = { -12f, -7f, 0f, 7f, 12f };

        public GameObject Root;
        public BattleLoop Loop;
        public ArenaConfig Config;
        public TowerData TowerData;
        public TowerData FortressData;
        public UnitData WarriorData;
        public SpellData FireballData;
        public CardData[] Cards;            // [0,2,4] Воїн (3), [1,3,5] Вогняна куля (4)
        public DeckData Deck;
        public LanePath[] Lanes;
        public Tower[] PlayerTowers;
        public Tower PlayerFortress;
        public Tower[] EnemyTowers;
        public Tower EnemyFortress;
        public ArenaContext Context;
        public UnitFactory Factory;
        private Sprite _sprite;
        private Texture2D _texture;

        /// <summary>Будує арену й ініціалізує башти. Перед цим чистить UnitRegistry і GameEvents.</summary>
        public static TestArena Build()
        {
            UnitRegistry.Clear();
            GameEvents.ClearAll();
            var a = new TestArena();
            a.Root = new GameObject("TestArena");
            a.Loop = a.Root.AddComponent<BattleLoop>();
            a.Config = TestData.MakeConfig();
            a.TowerData = TestData.MakeTowerData(false, 1500f, 90f, 0.8f, 7.5f, 0.75f);
            a.FortressData = TestData.MakeTowerData(true, 3000f, 110f, 1.0f, 7.0f, 1.0f);
            a.WarriorData = TestData.MakeWarriorData();
            a.FireballData = TestData.MakeFireball();
            a.MakeDeck();
            a.Lanes = new[] { CreateLane(LaneId.Left, -LaneX, a.Root.transform), CreateLane(LaneId.Right, LaneX, a.Root.transform) };
            a.PlayerTowers = new[] { a.MakeTower("P_Tower_L", new Vector2(-LaneX, -TowerY)), a.MakeTower("P_Tower_R", new Vector2(LaneX, -TowerY)) };
            a.PlayerFortress = a.MakeTower("P_Fortress", new Vector2(0f, -FortressY));
            a.EnemyTowers = new[] { a.MakeTower("E_Tower_L", new Vector2(-LaneX, TowerY)), a.MakeTower("E_Tower_R", new Vector2(LaneX, TowerY)) };
            a.EnemyFortress = a.MakeTower("E_Fortress", new Vector2(0f, FortressY));
            a.Context = new ArenaContext(a.Config, a.Lanes, a.PlayerTowers, a.PlayerFortress, a.EnemyTowers, a.EnemyFortress);
            a.Factory = a.Root.AddComponent<UnitFactory>();
            a._sprite = TestData.MakeSprite(out a._texture);
            a.Factory.Setup(a._sprite, a.Root.transform);
            a.Factory.Init(a.Loop, a.Context);
            a.Context.Factory = a.Factory;
            a.Context.Spells = a.Root.AddComponent<SpellCaster>();
            a.Context.Spells.Init(a.Loop);
            a.InitSide(Team.Player, a.PlayerTowers, a.PlayerFortress);
            a.InitSide(Team.Enemy, a.EnemyTowers, a.EnemyFortress);
            return a;
        }

        /// <summary>Прибирає GameObject-и й ScriptableObject-и, чистить статику.</summary>
        public void Destroy()
        {
            Object.DestroyImmediate(Root);
            Object.DestroyImmediate(Config);
            Object.DestroyImmediate(TowerData);
            Object.DestroyImmediate(FortressData);
            Object.DestroyImmediate(WarriorData);
            Object.DestroyImmediate(FireballData);
            foreach (CardData c in Cards)
            {
                Object.DestroyImmediate(c);
            }
            Object.DestroyImmediate(Deck);
            Object.DestroyImmediate(_sprite);
            Object.DestroyImmediate(_texture);
            UnitRegistry.Clear();
            GameEvents.ClearAll();
        }

        /// <summary>Юніт без спрайта на позиції pos, одразу Init.</summary>
        public Unit SpawnUnit(UnitData data, Team team, LaneId lane, Vector2 pos)
        {
            var go = new GameObject(data.displayName);
            go.transform.SetParent(Root.transform);
            go.transform.position = pos;
            Unit unit = go.AddComponent<Unit>();
            unit.Init(data, team, Lanes[(int)lane], Loop, Context);
            return unit;
        }

        /// <summary>Дорога з 5 waypoint-ами (y = −12, −7, 0, 7, 12) на x.</summary>
        public static LanePath CreateLane(LaneId id, float x, Transform parent)
        {
            var lane = new GameObject("Lane_" + id);
            lane.transform.SetParent(parent);
            var points = new Transform[WaypointY.Length];
            for (int i = 0; i < WaypointY.Length; i++)
            {
                var wp = new GameObject("WP_" + i).transform;
                wp.SetParent(lane.transform);
                wp.position = new Vector3(x, WaypointY[i], 0f);
                points[i] = wp;
            }
            LanePath path = lane.AddComponent<LanePath>();
            path.Setup(id, points);
            return path;
        }

        // 6 різних CardData: парні — Воїн (3), непарні — Вогняна куля (4); будь-яка рука з 4 має обидва типи.
        private void MakeDeck()
        {
            Cards = new CardData[ArcaneTowers.Cards.Deck.DeckSize];   // повна назва: поле Deck (DeckData) ховає клас Deck
            for (int i = 0; i < Cards.Length; i++)
            {
                bool troop = i % 2 == 0;
                Cards[i] = troop ? TestData.MakeCard("warrior" + i, 3, WarriorData, null) : TestData.MakeCard("fireball" + i, 4, null, FireballData);
            }
            Deck = ScriptableObject.CreateInstance<DeckData>();
            Deck.cards = new List<CardData>(Cards);
        }

        private Tower MakeTower(string name, Vector2 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(Root.transform);
            go.transform.position = pos;
            return go.AddComponent<Tower>();
        }

        private void InitSide(Team team, Tower[] towers, Tower fortress)
        {
            for (int i = 0; i < towers.Length; i++)
            {
                towers[i].Init(TowerData, team, (LaneId)i, Loop);
            }
            fortress.Init(FortressData, team, null, Loop);
        }
    }
}
