// ============================================================
// Клас: UnitAnimationGenerator
// Відповідальність: генерує кодом (без Animation/Animator-вікон) AnimationClip-и Art/Animations/<Unit>_<Team>/{Idle,Run,Attack,Dead}.anim
//   з нарізаних спрайтів (кадри рядка зі SliceConfig, 10 fps, loop для Idle/Run) і AnimatorController Art/Animators/<Unit>_<Team>.controller
//   (параметри IsMoving/Attack/Dead; стани Idle→Run без exit time, AnyState→Attack→Idle після exit time, AnyState→Dead). Наприкінці будує префаби.
// Хто викликає / від чого залежить: меню Tools → Arcane Towers → Generate Animations або eval …UnitAnimationGenerator.GenerateAll().
//   Читає UnitVisualSpec.All і SliceConfig.asset; викликає UnitPrefabBuilder.BuildAll. Лише Editor; ідемпотентно (кліпи оновлюються на місці).
// Ключові правила GDD: §Р9 — ObjectReferenceKeyframe + EditorCurveBinding.PPtrCurve("", SpriteRenderer, m_Sprite), 10 fps, IsMoving/Attack/Dead.
// ============================================================
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using ArcaneTowers.Units;

namespace ArcaneTowers.Editor
{
    public static class UnitAnimationGenerator
    {
        public const float FrameRate = 10f;   // §Р9: анімації Tiny Swords — 10 fps
        public const string ClipsRoot = "Assets/_Game/Art/Animations";
        public const string ControllersRoot = "Assets/_Game/Art/Animators";
        public const string StateIdle = "Idle", StateRun = "Run", StateAttack = "Attack", StateDead = "Dead";

        [MenuItem("Tools/Arcane Towers/Generate Animations")]
        public static void GenerateAllMenu()
        {
            GenerateAll();
        }

        /// <summary>Кліпи + контролери для всіх UnitVisualSpec, потім префаби й посилання в UnitData.</summary>
        public static void GenerateAll()
        {
            PixelDroneBuilder.EnsureAll();                                   // E8-T9: кадри Дрона — до кліпів
            StoneGolemBuilder.EnsureAll();                                   // E8-T9: кам'яні аркуші Голема — до кліпів
            SpearmanSheetBuilder.EnsureAll();                                // Списник: гоблін зі списом — до кліпів
            SliceConfig config = SliceConfigCreator.CreateOrUpdate();        // записи Golem_* мають бути в конфігу
            if (config == null) throw new InvalidOperationException("Немає " + SliceConfig.AssetPath + " — спершу Create Slice Config і Slice All");
            EnsureFolder(ClipsRoot);
            EnsureFolder(ControllersRoot);
            foreach (UnitVisualSpec spec in UnitVisualSpec.All)
                GenerateFor(spec, config);
            AssetDatabase.SaveAssets();
            UnitPrefabBuilder.BuildAll();
            Debug.Log("UnitAnimationGenerator: " + UnitVisualSpec.All.Length + " контролерів по 4 кліпи");
        }

        /// <summary>Чотири кліпи й контролер для одного юніта однієї команди.</summary>
        public static AnimatorController GenerateFor(UnitVisualSpec spec, SliceConfig config)
        {
            string folder = ClipsRoot + "/" + spec.Name;
            EnsureFolder(folder);
            AnimationClip idle = Clip(folder, StateIdle, Frames(spec, config, spec.idleAnim), true);
            AnimationClip run = Clip(folder, StateRun, Frames(spec, config, spec.runAnim), true);
            AnimationClip attack = Clip(folder, StateAttack, Frames(spec, config, spec.attackAnim), false);
            AnimationClip dead = Clip(folder, StateDead, DeadFrames(spec, config), false);
            return Controller(ControllersRoot + "/" + spec.Name + ".controller", idle, run, attack, dead);
        }

        /// <summary>Кадри анімації: рядок нарізаного аркуша (за SliceConfig) або одиночні спрайти Дрона.</summary>
        public static Sprite[] Frames(UnitVisualSpec spec, SliceConfig config, string animName)
        {
            if (spec.singleFrames != null) return LoadSingles(spec.singleFrames);
            return RowSprites(config, spec.sheetPrefix, animName);
        }

        private static Sprite[] DeadFrames(UnitVisualSpec spec, SliceConfig config)
        {
            if (spec.singleFrames != null) return new[] { LoadSingles(spec.singleFrames)[0] };
            return RowSprites(config, spec.deadPrefix, spec.deadAnim);
        }

        /// <summary>Спрайти рядка animName аркуша prefix у порядку колонок (імена {prefix}_{row}_{col}).</summary>
        public static Sprite[] RowSprites(SliceConfig config, string prefix, string animName)
        {
            SliceEntry e = config.FindByPrefix(prefix);
            if (e == null) throw new InvalidOperationException("SliceConfig не має аркуша з префіксом " + prefix);
            int row = -1;
            foreach (SliceRow r in e.rows)
                if (r.animName == animName) row = r.rowIndex;
            if (row < 0) throw new InvalidOperationException(prefix + ": немає рядка " + animName);
            string start = prefix + "_" + row + "_";
            var list = new List<Sprite>();
            foreach (UnityEngine.Object o in AssetDatabase.LoadAllAssetRepresentationsAtPath(e.path))
                if (o is Sprite s && s.name.StartsWith(start)) list.Add(s);
            list.Sort((a, b) => ColumnOf(a.name).CompareTo(ColumnOf(b.name)));
            if (list.Count == 0) throw new InvalidOperationException(prefix + " рядок " + row + ": спрайтів немає — запусти Slice All");
            return list.ToArray();
        }

        private static int ColumnOf(string spriteName)
        {
            return int.Parse(spriteName.Substring(spriteName.LastIndexOf('_') + 1));
        }

        private static Sprite[] LoadSingles(string[] paths)
        {
            var frames = new Sprite[paths.Length];
            for (int i = 0; i < paths.Length; i++)
            {
                frames[i] = AssetDatabase.LoadAssetAtPath<Sprite>(paths[i]);
                if (frames[i] == null) throw new InvalidOperationException("Немає спрайта " + paths[i]);
            }
            return frames;
        }

        /// <summary>Кліп з кадрами по 1/10 с через PPtr-криву m_Sprite SpriteRenderer-а того ж об'єкта (path ""); loopTime для Idle/Run.
        /// Існуючий кліп оновлюється на місці (GUID стабільний).</summary>
        public static AnimationClip Clip(string folder, string name, Sprite[] frames, bool loop)
        {
            string path = folder + "/" + name + ".anim";
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }
            clip.frameRate = FrameRate;
            var keys = new ObjectReferenceKeyframe[frames.Length];
            for (int i = 0; i < frames.Length; i++)
                keys[i] = new ObjectReferenceKeyframe { time = i / FrameRate, value = frames[i] };
            AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            settings.stopTime = frames.Length / FrameRate;   // щоб останній кадр теж тривав 1/10 с
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        /// <summary>Контролер: параметри IsMoving (Bool), Attack, Dead (Trigger); стани Idle (default), Run, Attack, Dead.
        /// Idle↔Run без exit time за IsMoving; AnyState→Attack за тригером, Attack→Idle після exit time; AnyState→Dead без виходу.</summary>
        public static AnimatorController Controller(string path, AnimationClip idle, AnimationClip run, AnimationClip attack, AnimationClip dead)
        {
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);   // перезаписує вміст, GUID лишається
            ctrl.AddParameter(UnitView.ParamIsMoving, AnimatorControllerParameterType.Bool);
            ctrl.AddParameter(UnitView.ParamAttack, AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter(UnitView.ParamDead, AnimatorControllerParameterType.Trigger);
            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            AnimatorState sIdle = State(sm, StateIdle, idle);
            AnimatorState sRun = State(sm, StateRun, run);
            AnimatorState sAttack = State(sm, StateAttack, attack);
            AnimatorState sDead = State(sm, StateDead, dead);
            sm.defaultState = sIdle;
            Instant(sIdle.AddTransition(sRun)).AddCondition(AnimatorConditionMode.If, 0f, UnitView.ParamIsMoving);
            Instant(sRun.AddTransition(sIdle)).AddCondition(AnimatorConditionMode.IfNot, 0f, UnitView.ParamIsMoving);
            AnimatorStateTransition toAttack = Instant(sm.AddAnyStateTransition(sAttack));
            toAttack.canTransitionToSelf = false;
            toAttack.AddCondition(AnimatorConditionMode.If, 0f, UnitView.ParamAttack);
            AnimatorStateTransition back = sAttack.AddTransition(sIdle);
            back.hasExitTime = true;
            back.exitTime = 1f;
            back.duration = 0f;
            AnimatorStateTransition toDead = Instant(sm.AddAnyStateTransition(sDead));
            toDead.canTransitionToSelf = false;
            toDead.AddCondition(AnimatorConditionMode.If, 0f, UnitView.ParamDead);
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static AnimatorState State(AnimatorStateMachine sm, string name, AnimationClip clip)
        {
            AnimatorState s = sm.AddState(name);
            s.motion = clip;
            return s;
        }

        private static AnimatorStateTransition Instant(AnimatorStateTransition t)
        {
            t.hasExitTime = false;
            t.duration = 0f;
            return t;
        }

        /// <summary>Створює папку в AssetDatabase рівень за рівнем (Assets/… існує).</summary>
        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }
    }
}
