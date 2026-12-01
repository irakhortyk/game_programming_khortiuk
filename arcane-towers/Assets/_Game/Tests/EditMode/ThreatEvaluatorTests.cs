// ============================================================
// Клас: ThreatEvaluatorTests
// Відповідальність: перевіряє ThreatEvaluator (порожнє поле → 0; Голем біля башти > Лучник далеко; поза радіусом не рахується; HP масштабує; NeedsAntiAir)
//   і LaneAnalysis (слабша дорога — менше HP, знищена = 0 → найслабша; частка HP).
// Хто викликає / від чого залежить: Unity Test Runner; AIContext заповнюється вручну (без сцени).
// Ключові правила GDD: §8 «захищається, якщо вороги наблизилися до башти», «атакує слабшу башту».
// ============================================================
using ArcaneTowers.AI;
using ArcaneTowers.Core;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class ThreatEvaluatorTests
    {
        private const float Radius = 8f;
        private static readonly Vector2 LeftTower = new Vector2(-5.5f, 9.5f);
        private static readonly Vector2 RightTower = new Vector2(5.5f, 9.5f);

        private static AIContext Context()
        {
            return new AIContext
            {
                Team = Team.Enemy,
                OwnTowerHp = new[] { 1500f, 1500f },
                OwnTowerMaxHp = new[] { 1500f, 1500f },
                OwnTowerPos = new[] { LeftTower, RightTower },
                OwnFortressHp = 3000f,
                OwnFortressPos = new Vector2(0f, 13f),
                EnemyTowerHp = new[] { 1500f, 1500f },
                EnemyTowerMaxHp = new[] { 1500f, 1500f }
            };
        }

        private static UnitSnapshot Enemy(Vector2 pos, int cost, float hpFraction = 1f, TargetKind kind = TargetKind.Ground)
        {
            return new UnitSnapshot { position = pos, kind = kind, hp = 100f * hpFraction, maxHp = 100f, cost = cost };
        }

        [Test]
        public void EmptyField_ZeroThreat_NoAntiAir()
        {
            AIContext c = Context();
            Assert.AreEqual(0f, ThreatEvaluator.LaneThreat(c, LaneId.Left, Radius));
            Assert.IsFalse(ThreatEvaluator.NeedsAntiAir(c, LaneId.Left, Radius));
        }

        [Test]
        public void GolemNearTower_MoreThreat_ThanArcherFar()
        {
            AIContext c = Context();
            c.Enemies.Add(Enemy(LeftTower + new Vector2(0f, -2f), 5));     // Голем за 2 тайли від лівої башти
            c.Enemies.Add(Enemy(RightTower + new Vector2(0f, -7f), 3));    // Лучник за 7 тайлів від правої
            float left = ThreatEvaluator.LaneThreat(c, LaneId.Left, Radius);
            float right = ThreatEvaluator.LaneThreat(c, LaneId.Right, Radius);
            Assert.AreEqual(5f * (1f + 6f / 8f), left, 1e-4f);
            Assert.AreEqual(3f * (1f + 1f / 8f), right, 1e-4f);
            Assert.Greater(left, right);
        }

        [Test]
        public void OutsideRadius_Ignored_HpFractionScales()
        {
            AIContext c = Context();
            c.Enemies.Add(Enemy(LeftTower + new Vector2(0f, -9f), 5));          // 9 > 8 — не рахується
            Assert.AreEqual(0f, ThreatEvaluator.LaneThreat(c, LaneId.Left, Radius));
            c.Enemies.Add(Enemy(LeftTower + new Vector2(0f, -4f), 4, 0.5f));    // половина HP
            Assert.AreEqual(4f * 0.5f * (1f + 4f / 8f), ThreatEvaluator.LaneThreat(c, LaneId.Left, Radius), 1e-4f);
        }

        [Test]
        public void DeadTower_ThreatMeasuredFromFortress()
        {
            AIContext c = Context();
            c.OwnTowerHp[0] = 0f;
            c.Enemies.Add(Enemy(new Vector2(0f, 10f), 3));                   // 3 тайли від фортеці (0; 13), 12+ від лівої башти
            Assert.AreEqual(3f * (1f + 5f / 8f), ThreatEvaluator.LaneThreat(c, LaneId.Left, Radius), 1e-4f);
        }

        [Test]
        public void NeedsAntiAir_OnlyForAirInRadius()
        {
            AIContext c = Context();
            c.Enemies.Add(Enemy(LeftTower + new Vector2(0f, -3f), 3));
            Assert.IsFalse(ThreatEvaluator.NeedsAntiAir(c, LaneId.Left, Radius));
            c.Enemies.Add(Enemy(LeftTower + new Vector2(0f, -3f), 4, 1f, TargetKind.Air));
            Assert.IsTrue(ThreatEvaluator.NeedsAntiAir(c, LaneId.Left, Radius));
            Assert.IsFalse(ThreatEvaluator.NeedsAntiAir(c, LaneId.Right, Radius), "Дрон далеко від правої");
        }

        [Test]
        public void WeakerEnemyLane_LowerHp_DestroyedIsWeakest_FractionFromMax()
        {
            AIContext c = Context();
            Assert.AreEqual(LaneId.Left, LaneAnalysis.WeakerEnemyLane(c), "рівні → ліва");
            c.EnemyTowerHp[1] = 900f;
            Assert.AreEqual(LaneId.Right, LaneAnalysis.WeakerEnemyLane(c));
            Assert.AreEqual(0.6f, LaneAnalysis.EnemyTowerHpFraction(c, LaneId.Right), 1e-4f);
            c.EnemyTowerHp[0] = 0f;
            Assert.AreEqual(LaneId.Left, LaneAnalysis.WeakerEnemyLane(c), "знищена = 0");
            Assert.AreEqual(0f, LaneAnalysis.EnemyTowerHpFraction(c, LaneId.Left));
        }
    }
}
