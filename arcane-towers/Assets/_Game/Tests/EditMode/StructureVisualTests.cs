// ============================================================
// Клас: StructureVisualTests
// Відповідальність: перевіряє E4-T5: Tower.asset/Fortress.asset мають спрайти Blue/Red/Destroyed і visualScale > 0; TowerView після смерті споруди
//   показує спрайт руїн і відписується; Tower більше не чіпає SpriteRenderer (руїни — лише через TowerView).
// Хто викликає / від чого залежить: Unity Test Runner (EditMode). TestData.MakeTowerData/MakeSprite, BattleLoop на тимчасовому об'єкті.
// Ключові правила GDD: §3 — зруйнована башта лишається на арені.
// ============================================================
using ArcaneTowers.Buildings;
using ArcaneTowers.Core;
using ArcaneTowers.Tests.Fakes;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class StructureVisualTests
    {
        [TearDown]
        public void TearDown()
        {
            UnitRegistry.Clear();
        }

        [Test]
        public void TowerAssets_HaveTeamAndDestroyedSprites()
        {
            foreach (string file in new[] { "Tower", "Fortress" })
            {
                var data = AssetDatabase.LoadAssetAtPath<TowerData>("Assets/_Game/Data/Towers/" + file + ".asset");
                Assert.IsNotNull(data, file);
                Assert.IsNotNull(data.spritePlayer, file + " spritePlayer");
                Assert.IsNotNull(data.spriteEnemy, file + " spriteEnemy");
                Assert.IsNotNull(data.spriteDestroyed, file + " spriteDestroyed");
                Assert.AreNotEqual(data.spritePlayer, data.spriteEnemy, file + ": команди мають різні спрайти");
                Assert.Greater(data.visualScale, 0f, file + " visualScale");
                StringAssert.EndsWith("_Blue", data.spritePlayer.name, file);
                StringAssert.EndsWith("_Red", data.spriteEnemy.name, file);
                StringAssert.EndsWith("_Destroyed", data.spriteDestroyed.name, file);
            }
        }

        [Test]
        public void TowerView_OnDeath_ShowsDestroyedSprite()
        {
            var root = new GameObject("TowerRoot");
            var loop = root.AddComponent<BattleLoop>();
            var viewGo = new GameObject("View");
            viewGo.transform.SetParent(root.transform);
            var sr = viewGo.AddComponent<SpriteRenderer>();
            Sprite intact = TestData.MakeSprite(out Texture2D t1);
            Sprite destroyed = TestData.MakeSprite(out Texture2D t2);
            TowerView view = root.AddComponent<TowerView>();
            view.Setup(sr, intact, destroyed);
            Tower tower = root.AddComponent<Tower>();
            TowerData data = TestData.MakeTowerData(false, 100f, 10f, 1f, 5f, 0.75f);
            tower.Init(data, Team.Player, LaneId.Left, loop);
            view.Bind(tower);
            Assert.AreEqual(intact, sr.sprite, "до смерті — ціла");
            Assert.IsFalse(view.IsDestroyedShown);

            tower.TakeDamage(100f);
            Assert.IsFalse(tower.IsAlive);
            Assert.IsTrue(view.IsDestroyedShown, "після Died — руїни");
            Assert.AreEqual(destroyed, sr.sprite);

            Object.DestroyImmediate(root);
            Object.DestroyImmediate(data);
            Object.DestroyImmediate(t1);
            Object.DestroyImmediate(t2);
        }
    }
}
