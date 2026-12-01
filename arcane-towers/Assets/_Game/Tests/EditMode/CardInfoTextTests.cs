// ============================================================
// Клас: CardInfoTextTests
// Відповідальність: тести CardInfoText — текст характеристик війська й заклинань береться з даних; перелік цілей маски; усі карти з Data/Cards
//   дають непорожній опис (нова карта без коду теж).
// Хто викликає / від чого залежить: Unity Test Runner (EditMode). CardInfoText, CardData, UnitData, SpellData, AssetDatabase.
// Ключові правила GDD: §5–§6 — характеристики карт.
// ============================================================
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.UI;
using ArcaneTowers.Units;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class CardInfoTextTests
    {
        [Test]
        public void Troop_ListsStatsFromData()
        {
            var unit = ScriptableObject.CreateInstance<UnitData>();
            unit.kind = TargetKind.Air;
            unit.maxHp = 550f;
            unit.damage = 80f;
            unit.attackInterval = 1.5f;
            unit.attackRange = 1.6f;
            unit.moveSpeed = 2f;
            unit.targets = TargetMask.Ground | TargetMask.Building;
            var card = ScriptableObject.CreateInstance<CardData>();
            card.kind = CardKind.Troop;
            card.unit = unit;
            card.spawnCount = 2;
            Assert.AreEqual("Літає ×2\nHP: 550\nШкода: 80 / 1,5 с\nДальність: 1,6\nШвидкість: 2\nБ'є: землю, споруди", CardInfoText.Describe(card));
            Object.DestroyImmediate(unit);
            Object.DestroyImmediate(card);
        }

        [Test]
        public void Spell_DamageAndHeal()
        {
            var spell = ScriptableObject.CreateInstance<SpellData>();
            spell.effect = SpellEffect.Damage;
            spell.damage = 400f;
            spell.buildingDamageMultiplier = 0.25f;
            spell.radius = 2.5f;
            spell.delay = 1f;
            var card = ScriptableObject.CreateInstance<CardData>();
            card.kind = CardKind.Spell;
            card.spell = spell;
            Assert.AreEqual("Заклинання\nШкода: 400\nСпорудам: ×0,25\nРадіус: 2,5\nЗатримка: 1 с", CardInfoText.Describe(card));
            spell.effect = SpellEffect.Heal;
            spell.heal = 300f;
            Assert.AreEqual("Заклинання\nЛікує: 300\nРадіус: 2,5\nЗатримка: 1 с", CardInfoText.Describe(card));
            Object.DestroyImmediate(spell);
            Object.DestroyImmediate(card);
        }

        [Test]
        public void Targets_NamesEachFlag()
        {
            Assert.AreEqual("землю, повітря, споруди", CardInfoText.Targets(TargetMask.All));
            Assert.AreEqual("повітря", CardInfoText.Targets(TargetMask.Air));
            Assert.AreEqual("нічого", CardInfoText.Targets(TargetMask.None));
        }

        [Test]
        public void AllCardAssets_HaveDescription()
        {
            string[] guids = AssetDatabase.FindAssets("t:CardData", new[] { "Assets/_Game/Data/Cards" });
            Assert.GreaterOrEqual(guids.Length, 6);
            foreach (string guid in guids)
            {
                var card = AssetDatabase.LoadAssetAtPath<CardData>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsNotEmpty(CardInfoText.Describe(card), card.cardId);
            }
        }
    }
}
