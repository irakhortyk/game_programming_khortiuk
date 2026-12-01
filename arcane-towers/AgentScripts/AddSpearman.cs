// ============================================================
// Клас: AddSpearman
// Відповідальність: перевірка data-driven (E7-T5): додає карту «Списник» ЛИШЕ даними — копії асетів Воїна (AssetDatabase.CopyAsset) зі зміненими
//   полями через SerializedObject: Data/Units/Spearman.asset (HP 700, шкода 80, дальність 1,6, інтервал 1,0, цілі Ground|Air),
//   Prefabs/Units/Spearman_{Player,Enemy}.prefab (копії префабів Воїна з бронзовим tint тіла), Data/Cards/Spearman.asset (ціна 3),
//   іконка — CardIconBuilder.BuildAll (той самий генератор, що для всіх карт: кадр тіла префаба з його tint), у PlayerDeck Лікування → Списник.
//   Play: Prepare() гортає колоду, доки Списник не прийде в руку, і вибирає його; Place() ставить ворожого Дрона й грає Списника справжнім PlayerInputController.TryPlayAt;
//   Check() друкує ціль Списника й HP Дрона. Remove() відкочує все. Жодного нового класу в Assets/.
// Хто викликає / від чого залежить: агент: `unity command script run --file AgentScripts/AddSpearman.cs --entry ArcaneTowers.AgentScripts.AddSpearman.<Add|Prepare|Place|Check|Remove>`.
// Ключові правила GDD: CLAUDE.md — «нова карта додається БЕЗ правки C#: новий .asset + додати в DeckData».
// ============================================================
using System.Reflection;
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.Match;
using ArcaneTowers.UI;
using ArcaneTowers.Units;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.AgentScripts
{
    public static class AddSpearman
    {
        private const string Data = "Assets/_Game/Data/";
        private const string Prefabs = "Assets/_Game/Prefabs/Units/";
        private static readonly Color Bronze = new Color(1f, 0.8f, 0.55f, 1f);   // tint тіла — щоб Списника не сплутати з Воїном

        /// <summary>Створює асети Списника й кладе його в колоду гравця замість Лікування.</summary>
        public static void Add()
        {
            AssetDatabase.CopyAsset(Data + "Units/Warrior.asset", Data + "Units/Spearman.asset");
            AssetDatabase.CopyAsset(Prefabs + "Warrior_Player.prefab", Prefabs + "Spearman_Player.prefab");
            AssetDatabase.CopyAsset(Prefabs + "Warrior_Enemy.prefab", Prefabs + "Spearman_Enemy.prefab");
            AssetDatabase.CopyAsset(Data + "Cards/Warrior.asset", Data + "Cards/Spearman.asset");
            TintBody(Prefabs + "Spearman_Player.prefab");
            TintBody(Prefabs + "Spearman_Enemy.prefab");

            var unit = new SerializedObject(AssetDatabase.LoadAssetAtPath<UnitData>(Data + "Units/Spearman.asset"));
            unit.FindProperty("displayName").stringValue = "Гоблін";
            unit.FindProperty("maxHp").floatValue = 550f;          // v1.2: було 700 — разом із Building у цілях
            unit.FindProperty("damage").floatValue = 80f;
            unit.FindProperty("attackRange").floatValue = 1.6f;
            unit.FindProperty("attackInterval").floatValue = 1.0f;
            unit.FindProperty("targets").intValue = (int)(TargetMask.Ground | TargetMask.Air | TargetMask.Building);   // v1.2: + Building — інакше стояв біля башти без діла
            unit.FindProperty("visualPrefabPlayer").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Spearman_Player.prefab");
            unit.FindProperty("visualPrefabEnemy").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Spearman_Enemy.prefab");
            unit.FindProperty("tintPlayer").colorValue = Bronze;
            unit.FindProperty("tintEnemy").colorValue = Bronze;
            unit.ApplyModifiedPropertiesWithoutUndo();

            var card = new SerializedObject(AssetDatabase.LoadAssetAtPath<CardData>(Data + "Cards/Spearman.asset"));
            card.FindProperty("cardId").stringValue = "spearman";
            card.FindProperty("displayName").stringValue = "Гоблін";
            card.FindProperty("cost").intValue = 3;
            card.FindProperty("unit").objectReferenceValue = AssetDatabase.LoadAssetAtPath<UnitData>(Data + "Units/Spearman.asset");
            card.ApplyModifiedPropertiesWithoutUndo();

            var deck = new SerializedObject(AssetDatabase.LoadAssetAtPath<DeckData>(Data + "Decks/PlayerDeck.asset"));
            SerializedProperty cards = deck.FindProperty("cards");
            var heal = AssetDatabase.LoadAssetAtPath<CardData>(Data + "Cards/Heal.asset");
            for (int i = 0; i < cards.arraySize; i++)
            {
                if (cards.GetArrayElementAtIndex(i).objectReferenceValue == heal)
                {
                    cards.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<CardData>(Data + "Cards/Spearman.asset");
                }
            }
            deck.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log("AddSpearman: icons " + ArcaneTowers.Editor.CardIconBuilder.BuildAll() + ", deck size " + cards.arraySize);
        }

        // Тіло (дочірній Body) копії префаба — бронзовий відтінок; решта (тінь, кільце, смуга HP, аніматор Воїна) — як є.
        private static void TintBody(string path)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            root.transform.Find("Body").GetComponent<SpriteRenderer>().color = Bronze;
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        /// <summary>Крок 1 у Play після «Грати»: енергія 10, справжніми розіграшами гортати руку, доки Списник не прийде; вибрати його (золота рамка).</summary>
        public static void Prepare()
        {
            var game = Object.FindAnyObjectByType<GameManager>();
            var input = Object.FindAnyObjectByType<PlayerInputController>();
            ArenaContext ctx = Object.FindAnyObjectByType<ArenaInstaller>().Context;
            for (int guard = 0; guard < 6 && Index(game) < 0; guard++)
            {
                SetEnergy(game, 10f);
                input.SelectCard(0);
                input.TryPlayAt(new Vector2(ctx.Config.rightLaneX, -12f));   // будь-яка інша карта — у праву зону, щоб прокрутити колоду
            }
            SetEnergy(game, 10f);
            input.SelectCard(Index(game));
            Debug.Log("AddSpearman.Prepare: Списник у слоті " + Index(game));
        }

        /// <summary>Крок 2: ворожий Дрон біля річки (поза радіусом обох башт — наша б'є до y ≈ −1,25, ворожа від y ≈ 1,25), Списник — у ліву зону біля мосту.</summary>
        public static void Place()
        {
            var input = Object.FindAnyObjectByType<PlayerInputController>();
            ArenaContext ctx = Object.FindAnyObjectByType<ArenaInstaller>().Context;
            var drone = AssetDatabase.LoadAssetAtPath<UnitData>(Data + "Units/Drone.asset");
            ctx.Factory.Spawn(drone, Team.Enemy, LaneId.Left, new Vector2(ctx.Config.leftLaneX, 0.8f));
            PlayResult result = input.TryPlayAt(new Vector2(ctx.Config.leftLaneX, -2.5f));
            Debug.Log("AddSpearman.Place: " + result);
        }

        private static void SetEnergy(GameManager game, float value)
        {
            typeof(EnergyBank).GetField("_current", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(game.Player.Energy, value);
        }

        /// <summary>Друкує, кого атакує кожен Списник, і HP ворожих Дронів.</summary>
        public static void Check()
        {
            var sb = new System.Text.StringBuilder("AddSpearman.Check:");
            foreach (ITargetable t in UnitRegistry.All)
            {
                if (!(t is Unit u)) continue;
                if (u.Data.name == "Spearman") sb.Append($" Spearman[{u.Team}] state={u.State} target={(u.Combat.CurrentTarget is Unit tu ? tu.Data.name : u.Combat.CurrentTarget?.ToString() ?? "none")};");
                if (u.Data.name == "Drone") sb.Append($" Drone[{u.Team}] hp={u.Health.Current}/{u.Health.Max};");
            }
            Debug.Log(sb.ToString());
        }

        /// <summary>Відкат: колода — Лікування назад, асети Списника видалено, іконки перегенеровано.</summary>
        public static void Remove()
        {
            var deck = new SerializedObject(AssetDatabase.LoadAssetAtPath<DeckData>(Data + "Decks/PlayerDeck.asset"));
            SerializedProperty cards = deck.FindProperty("cards");
            var spear = AssetDatabase.LoadAssetAtPath<CardData>(Data + "Cards/Spearman.asset");
            for (int i = 0; i < cards.arraySize; i++)
            {
                if (spear != null && cards.GetArrayElementAtIndex(i).objectReferenceValue == spear)
                {
                    cards.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<CardData>(Data + "Cards/Heal.asset");
                }
            }
            deck.ApplyModifiedPropertiesWithoutUndo();
            foreach (string p in new[] { Data + "Cards/Spearman.asset", Data + "Units/Spearman.asset", Prefabs + "Spearman_Player.prefab", Prefabs + "Spearman_Enemy.prefab",
                "Assets/_Game/Art/CardIcons/spearman.png", "Assets/_Game/Art/CardIcons/spearman_off.png" })
            {
                AssetDatabase.DeleteAsset(p);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("AddSpearman.Remove: done");
        }

        private static int Index(GameManager game)
        {
            for (int i = 0; i < Deck.HandSize; i++)
            {
                if (game.Player.Deck.Hand[i].cardId == "spearman") return i;
            }
            return -1;
        }
    }
}
