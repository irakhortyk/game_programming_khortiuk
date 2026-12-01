// ============================================================
// Клас: SpellTests
// Відповідальність: перевіряє SpellCaster на TestArena: Вогняна куля б'є лише ворогів у радіусі після 0,6 с (350; споруді 140), без friendly fire;
//   Лікування миттєве, не вище Max, не лікує ворогів і споруди; події SpellCast/SpellResolved; смерть цілі не ламає прохід.
// Хто викликає / від чого залежить: Unity Test Runner; TestArena (Воїн 900 HP, башти 1500), SpellData через CreateInstance.
// Ключові правила GDD: §Р6 — Вогняна куля 350 / 2,5 / ×0,4 / 0,6 с; Лікування +350 / 3,0 / свої юніти.
// ============================================================
using ArcaneTowers.Buildings;
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.Tests.Fakes;
using ArcaneTowers.Units;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class SpellTests
    {
        private static readonly Vector2 Point = new Vector2(0f, -4f);   // далеко від усіх споруд
        private TestArena _arena;
        private SpellCaster _caster;
        private SpellData _fireball;
        private SpellData _heal;

        [SetUp]
        public void SetUp()
        {
            _arena = TestArena.Build();
            _caster = _arena.Root.AddComponent<SpellCaster>();
            _caster.Init(_arena.Loop);
            _fireball = ScriptableObject.CreateInstance<SpellData>();
            _fireball.effect = SpellEffect.Damage;
            _fireball.radius = 2.5f;
            _fireball.delay = 0.6f;
            _fireball.damage = 350f;
            _fireball.buildingDamageMultiplier = 0.4f;
            _heal = ScriptableObject.CreateInstance<SpellData>();
            _heal.effect = SpellEffect.Heal;
            _heal.radius = 3f;
            _heal.delay = 0f;
            _heal.heal = 350f;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_fireball);
            Object.DestroyImmediate(_heal);
            _arena.Destroy();
        }

        private Unit Warrior(Team team, Vector2 pos) => _arena.SpawnUnit(_arena.WarriorData, team, LaneId.Left, pos);

        [Test]
        public void Fireball_DamagesOnlyEnemiesInRadius_AfterDelay()
        {
            Unit e1 = Warrior(Team.Enemy, Point);
            Unit e2 = Warrior(Team.Enemy, Point + new Vector2(1f, 0f));
            Unit e3 = Warrior(Team.Enemy, Point + new Vector2(0f, -2f));      // 2 − 0,35 = 1,65 ≤ 2,5
            Unit far = Warrior(Team.Enemy, Point + new Vector2(0f, 4f));      // 4 − 0,35 = 3,65 > 2,5
            Unit own = Warrior(Team.Player, Point);
            _caster.Cast(_fireball, Team.Player, Point);
            _caster.Tick(0.3f);
            Assert.AreEqual(900f, e1.Health.Current, "до 0,6 с шкоди немає");
            Assert.AreEqual(1, _caster.PendingCount);
            _caster.Tick(0.31f);
            Assert.AreEqual(550f, e1.Health.Current);
            Assert.AreEqual(550f, e2.Health.Current);
            Assert.AreEqual(550f, e3.Health.Current);
            Assert.AreEqual(900f, far.Health.Current);
            Assert.AreEqual(900f, own.Health.Current, "без friendly fire");
            Assert.AreEqual(0, _caster.PendingCount);
        }

        [Test]
        public void Fireball_EnemyTowerTakes140_OwnTowerUntouched()
        {
            Tower enemyTower = _arena.EnemyTowers[0];
            Tower ownTower = _arena.PlayerTowers[0];
            _caster.Cast(_fireball, Team.Player, enemyTower.Position);
            _caster.Cast(_fireball, Team.Player, ownTower.Position);
            _caster.Tick(0.6f);
            Assert.AreEqual(1500f - 140f, enemyTower.Health.Current);
            Assert.AreEqual(1500f, ownTower.Health.Current);
        }

        [Test]
        public void Heal_RestoresOwnUnits_Immediately_CappedAtMax()
        {
            Unit hurt = Warrior(Team.Player, Point);
            hurt.TakeDamage(500f);                                            // 400
            Unit almostFull = Warrior(Team.Player, Point + new Vector2(1f, 0f));
            almostFull.TakeDamage(100f);                                      // 800
            _caster.Cast(_heal, Team.Player, Point);                          // delay 0 → без Tick
            Assert.AreEqual(750f, hurt.Health.Current);
            Assert.AreEqual(900f, almostFull.Health.Current, "не вище Max");
            Assert.AreEqual(0, _caster.PendingCount);
        }

        [Test]
        public void Heal_SkipsEnemiesAndBuildings()
        {
            Unit enemy = Warrior(Team.Enemy, Point);
            enemy.TakeDamage(500f);
            Tower ownTower = _arena.PlayerTowers[0];
            ownTower.TakeDamage(300f);
            _caster.Cast(_heal, Team.Player, Point);
            _caster.Cast(_heal, Team.Player, ownTower.Position);
            Assert.AreEqual(400f, enemy.Health.Current);
            Assert.AreEqual(1200f, ownTower.Health.Current);
        }

        [Test]
        public void Events_CastImmediately_ResolvedOnTrigger_WithHitCount()
        {
            int cast = 0, resolved = 0, hits = -1;
            GameEvents.SpellCast += (s, t, p) => cast++;
            GameEvents.SpellResolved += (s, t, p, h) => { resolved++; hits = h; };
            Warrior(Team.Enemy, Point);
            Warrior(Team.Enemy, Point + new Vector2(0.5f, 0f));
            _caster.Cast(_fireball, Team.Player, Point);
            Assert.AreEqual(1, cast);
            Assert.AreEqual(0, resolved);
            _caster.Tick(0.6f);
            Assert.AreEqual(1, resolved);
            Assert.AreEqual(2, hits);
        }

        [Test]
        public void Fireball_KillsLowUnit_WithoutBreakingLoop()
        {
            Unit weak = Warrior(Team.Enemy, Point);
            weak.TakeDamage(800f);                                            // 100 → куля вб'є
            Unit strong = Warrior(Team.Enemy, Point + new Vector2(1f, 0f));
            _caster.Cast(_fireball, Team.Player, Point);
            _caster.Tick(0.6f);
            Assert.IsFalse(weak.IsAlive);
            Assert.AreEqual(550f, strong.Health.Current);
        }
    }
}
