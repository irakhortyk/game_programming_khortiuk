// ============================================================
// Клас: ProjectileTests
// Відповідальність: перевіряє Projectile: летить зі швидкістю speed, влучає при ≤ 0,2 від краю цілі й наносить шкоду один раз; мертва ціль — зникає без шкоди.
// Хто викликає / від чого залежить: Unity Test Runner (EditMode); BattleLoop на тимчасовому GameObject, FakeTarget. Об'єкти прибирає TearDown.
// Ключові правила GDD: §Р6 — снаряд не промахується.
// ============================================================
using ArcaneTowers.Core;
using ArcaneTowers.Tests.Fakes;
using ArcaneTowers.Units;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class ProjectileTests
    {
        private const float Eps = 0.0001f;

        private GameObject _loopGo;
        private BattleLoop _loop;
        private Projectile _projectile;

        [SetUp]
        public void SetUp()
        {
            _loopGo = new GameObject("Loop");
            _loop = _loopGo.AddComponent<BattleLoop>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_projectile != null)
            {
                Object.DestroyImmediate(_projectile.gameObject);
            }
            Object.DestroyImmediate(_loopGo);
        }

        [Test]
        public void FliesAtSpeed_HitsOnce_AndStops()
        {
            var target = new FakeTarget(1, Team.Enemy, TargetKind.Ground, new Vector2(0f, 3f));
            _projectile = Projectile.Create(target, Vector2.zero, 50f, 10f, _loop);
            Assert.AreEqual(1, _loop.Count);

            _loop.Step(0.1f);
            Assert.AreEqual(1f, _projectile.transform.position.y, Eps);
            Assert.AreEqual(0f, target.DamageTaken, Eps);

            _loop.Step(0.1f);
            _loop.Step(0.1f);                                       // y = 3 → влучання
            Assert.AreEqual(50f, target.DamageTaken, Eps);
            Assert.IsTrue(_projectile.IsDone);
            Assert.AreEqual(0, _loop.Count);

            _loop.Step(0.1f);
            Assert.AreEqual(50f, target.DamageTaken, Eps);          // другого удару нема
        }

        [Test]
        public void HitsAtTargetEdge_UsingRadius()
        {
            var fat = new FakeTarget(1, Team.Enemy, TargetKind.Building, new Vector2(0f, 3f), 1f);   // край на y = 2
            _projectile = Projectile.Create(fat, Vector2.zero, 50f, 10f, _loop);

            _loop.Step(0.1f);
            _loop.Step(0.1f);                                       // y = 2: до краю 0 ≤ 0,2

            Assert.AreEqual(50f, fat.DamageTaken, Eps);
        }

        [Test]
        public void DeadTarget_DisappearsWithoutDamage()
        {
            var target = new FakeTarget(1, Team.Enemy, TargetKind.Ground, new Vector2(0f, 3f)) { IsAlive = false };
            _projectile = Projectile.Create(target, Vector2.zero, 50f, 10f, _loop);

            _loop.Step(0.1f);

            Assert.IsTrue(_projectile.IsDone);
            Assert.AreEqual(0f, target.DamageTaken, Eps);
            Assert.AreEqual(0, _loop.Count);
        }
    }
}
