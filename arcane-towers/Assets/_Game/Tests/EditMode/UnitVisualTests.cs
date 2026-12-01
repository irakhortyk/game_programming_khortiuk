// ============================================================
// Клас: UnitVisualTests
// Відповідальність: перевіряє результат E4-T3 у стані репозиторію: у кожного UnitData є префаби обох команд з UnitView і Animator; кожен
//   контролер має 4 стани (Idle за замовчуванням, Run, Attack, Dead) і 3 параметри; кліпи 10 fps, Idle/Run зациклені, Attack/Dead ні;
//   RowSprites повертає кадри рядка в порядку колонок.
// Хто викликає / від чого залежить: Unity Test Runner (EditMode). Читає AssetDatabase, нічого не змінює.
// Ключові правила GDD: §Р9.
// ============================================================
using ArcaneTowers.Editor;
using ArcaneTowers.Units;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class UnitVisualTests
    {
        private static readonly string[] UnitNames = { "Warrior", "Archer", "Golem", "Drone" };

        [Test]
        public void EveryUnit_HasBothPrefabs_WithViewAndAnimator()
        {
            foreach (string unit in UnitNames)
            {
                var data = AssetDatabase.LoadAssetAtPath<UnitData>("Assets/_Game/Data/Units/" + unit + ".asset");
                Assert.IsNotNull(data, unit);
                foreach (GameObject prefab in new[] { data.visualPrefabPlayer, data.visualPrefabEnemy })
                {
                    Assert.IsNotNull(prefab, unit + ": немає префаба — Tools → Arcane Towers → Generate Animations");
                    Assert.IsNotNull(prefab.GetComponent<UnitView>(), prefab.name + " UnitView");
                    Animator animator = prefab.GetComponentInChildren<Animator>();
                    Assert.IsNotNull(animator, prefab.name + " Animator");
                    Assert.IsNotNull(animator.runtimeAnimatorController, prefab.name + " controller");
                    Assert.IsNotNull(prefab.GetComponentInChildren<SpriteRenderer>(), prefab.name + " SpriteRenderer");
                }
            }
        }

        [Test]
        public void EveryController_Has4States_IdleDefault_3Params()
        {
            foreach (UnitVisualSpec spec in UnitVisualSpec.All)
            {
                var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(UnitAnimationGenerator.ControllersRoot + "/" + spec.Name + ".controller");
                Assert.IsNotNull(ctrl, spec.Name);
                AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
                Assert.AreEqual(4, sm.states.Length, spec.Name + " станів");
                Assert.AreEqual(UnitAnimationGenerator.StateIdle, sm.defaultState.name, spec.Name + " default");
                foreach (string name in new[] { "Idle", "Run", "Attack", "Dead" })
                    Assert.IsNotNull(FindState(sm, name), spec.Name + " стан " + name);
                Assert.AreEqual(3, ctrl.parameters.Length, spec.Name + " параметрів");
                Assert.AreEqual(AnimatorControllerParameterType.Bool, Param(ctrl, UnitView.ParamIsMoving).type);
                Assert.AreEqual(AnimatorControllerParameterType.Trigger, Param(ctrl, UnitView.ParamAttack).type);
                Assert.AreEqual(AnimatorControllerParameterType.Trigger, Param(ctrl, UnitView.ParamDead).type);
            }
        }

        [Test]
        public void Clips_10fps_IdleRunLoop_AttackDeadNot()
        {
            foreach (UnitVisualSpec spec in UnitVisualSpec.All)
            {
                var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(UnitAnimationGenerator.ControllersRoot + "/" + spec.Name + ".controller");
                foreach (ChildAnimatorState cs in ctrl.layers[0].stateMachine.states)
                {
                    var clip = cs.state.motion as AnimationClip;
                    Assert.IsNotNull(clip, spec.Name + "/" + cs.state.name + " без кліпу");
                    Assert.AreEqual(UnitAnimationGenerator.FrameRate, clip.frameRate, clip.name);
                    bool loop = cs.state.name == UnitAnimationGenerator.StateIdle || cs.state.name == UnitAnimationGenerator.StateRun;
                    Assert.AreEqual(loop, AnimationUtility.GetAnimationClipSettings(clip).loopTime, spec.Name + "/" + clip.name + " loopTime");
                    ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"));
                    Assert.IsNotNull(keys, clip.name);
                    Assert.Greater(keys.Length, 0, spec.Name + "/" + clip.name + " кадрів");
                }
            }
        }

        [Test]
        public void RowSprites_WarriorBlueRun_6FramesInColumnOrder()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<SliceConfig>(SliceConfig.AssetPath);
            Sprite[] run = UnitAnimationGenerator.RowSprites(cfg, "Warrior_Blue", "Run");
            Assert.AreEqual(6, run.Length);
            for (int i = 0; i < run.Length; i++)
                Assert.AreEqual("Warrior_Blue_1_" + i, run[i].name);
        }

        [Test]
        public void UnitData_VisualParams_Seeded_PrefabsHaveHpBar()
        {
            var golem = AssetDatabase.LoadAssetAtPath<UnitData>("Assets/_Game/Data/Units/Golem.asset");
            var drone = AssetDatabase.LoadAssetAtPath<UnitData>("Assets/_Game/Data/Units/Drone.asset");
            var warrior = AssetDatabase.LoadAssetAtPath<UnitData>("Assets/_Game/Data/Units/Warrior.asset");
            Assert.AreEqual(2.0f, golem.visualScale, 0.001f, "Голем ×2,0 (E8-T6: усі юніти ×1,2 для читабельності на 1080p)");
            Assert.AreEqual(Color.white, golem.tintPlayer, "E8-T9: Голем — власний кам'яний аркуш, без темного tint");
            Assert.AreEqual(0.95f, drone.visualScale, 0.001f, "Дрон 0,95 (E8-T6)");
            Assert.AreEqual(0.7f, drone.visualHeight, 0.001f, "Дрон на висоті 0,7 (E8-T6)");
            Assert.AreEqual(Color.white, drone.tintPlayer, "E8-T9: синій і червоний піксельний Дрон — окремі кадри, без tint");
            Assert.AreEqual(Color.white, drone.tintEnemy);
            Assert.AreEqual(0f, warrior.visualHeight, "наземні на землі");
            foreach (string unit in UnitNames)
            {
                var data = AssetDatabase.LoadAssetAtPath<UnitData>("Assets/_Game/Data/Units/" + unit + ".asset");
                Assert.IsNotNull(data.visualPrefabPlayer.GetComponentInChildren<UnitHpBar>(true), unit + " без UnitHpBar");
                Transform body = data.visualPrefabPlayer.transform.Find("Body");
                Assert.AreEqual(data.visualScale, body.localScale.x, 0.001f, unit + " масштаб Body = visualScale");
                Assert.AreEqual(data.visualHeight, body.localPosition.y, 0.001f, unit + " висота Body = visualHeight");
            }
        }

        private static AnimatorState FindState(AnimatorStateMachine sm, string name)
        {
            foreach (ChildAnimatorState cs in sm.states)
                if (cs.state.name == name) return cs.state;
            return null;
        }

        private static AnimatorControllerParameter Param(AnimatorController ctrl, string name)
        {
            foreach (AnimatorControllerParameter p in ctrl.parameters)
                if (p.name == name) return p;
            Assert.Fail(ctrl.name + ": немає параметра " + name);
            return null;
        }
    }
}
