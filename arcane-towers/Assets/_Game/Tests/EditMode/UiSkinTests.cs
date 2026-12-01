// ============================================================
// Клас: UiSkinTests
// Відповідальність: перевіряє E4-T8 у стані репозиторію: шрифт гри GameFont SDF існує, статичний, містить кирилицю (Я, ї, Ґ) і є шрифтом за замовчуванням
//   TMP; E8-T3 — заголовковий HeadFont SDF (Russo One) статичний, з кирилицею й цифрами, пресет обведення з увімкненим OUTLINE_ON; кожна з 6 карт має іконку 128×128.
// Хто викликає / від чого залежить: Unity Test Runner (EditMode). Читає AssetDatabase і TMP_Settings, нічого не змінює.
// Ключові правила GDD: §Р2 — TMP з кирилицею; §10 — іконки карт.
// ============================================================
using ArcaneTowers.Cards;
using ArcaneTowers.Editor;
using NUnit.Framework;
using TMPro;
using UnityEditor;

namespace ArcaneTowers.Tests
{
    public class UiSkinTests
    {
        [Test]
        public void GameFont_Exists_Static_HasCyrillic_IsTmpDefault()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpSetup.GameFontPath);
            Assert.IsNotNull(font, "немає " + TmpSetup.GameFontPath + " — Build Arena");
            Assert.AreEqual(AtlasPopulationMode.Static, font.atlasPopulationMode, "атлас має бути статичним");
            font.ReadFontAssetDefinition();
            foreach (char c in "ЯїҐєАяabc09:–")
                Assert.IsTrue(font.characterLookupTable.ContainsKey(c), "немає символу " + c);
            Assert.AreEqual(font, TMP_Settings.defaultFontAsset, "GameFont — шрифт за замовчуванням TMP");
        }

        [Test]
        public void HeadFont_Exists_Static_HasCyrillic_OutlinePreset()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpSetup.HeadFontPath);
            Assert.IsNotNull(font, "немає " + TmpSetup.HeadFontPath + " — Build Arena (E8-T3)");
            Assert.AreEqual(AtlasPopulationMode.Static, font.atlasPopulationMode, "атлас має бути статичним");
            font.ReadFontAssetDefinition();
            foreach (char c in "ПЕРЕМОГАЯїҐєІіВиШ0123456789:–")
                Assert.IsTrue(font.characterLookupTable.ContainsKey(c), "немає символу " + c);
            var outline = AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(TmpSetup.HeadOutlinePath);
            Assert.IsNotNull(outline, "немає пресета обведення");
            Assert.IsTrue(outline.IsKeywordEnabled(ShaderUtilities.Keyword_Outline), "обведення вимкнене");
        }

        [Test]
        public void AllCards_HaveIcons128()
        {
            string[] guids = AssetDatabase.FindAssets("t:CardData", new[] { "Assets/_Game/Data/Cards" });
            Assert.GreaterOrEqual(guids.Length, 6, "щонайменше 6 карт для колоди; нові карти додаються даними (E7-T5, Списник)");
            foreach (string guid in guids)
            {
                var card = AssetDatabase.LoadAssetAtPath<CardData>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsNotNull(card.icon, card.cardId + " без іконки — Build Card Icons");
                // rect, а не texture: після пакування в атлас (E4-T9) texture — це сторінка атласа
                Assert.AreEqual(CardIconBuilder.Size, (int)card.icon.rect.width, card.cardId);
                Assert.AreEqual(CardIconBuilder.Size, (int)card.icon.rect.height, card.cardId);
            }
        }
    }
}
