// ============================================================
// Клас: VisualAudit
// Відповідальність: машинна перевірка графіки за арт-біблією (E8-T1): рендерери з Default-Material, білі/сірі частинки без тонування,
//   uGUI Image без спрайта з кольором не з палітри, TMP з дефолтним шрифтом, піксель-арт Tiny Swords не з Point-фільтром,
//   тексти, що не влазять у свою рамку. Друкує звіт у консоль; сцену не змінює.
// Хто викликає / від чого залежить: агент (Edit або Play): `unity command script run --file AgentScripts/VisualAudit.cs --entry ArcaneTowers.AgentScripts.VisualAudit.Run`.
//   Кольори — GamePalette. FindObjectsByType дозволено (агент-скрипт).
// Ключові правила GDD: §10 — HUD у стилі гри.
// ============================================================
using System.Collections.Generic;
using System.Text;
using ArcaneTowers.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers.AgentScripts
{
    public static class VisualAudit
    {
        private const int MaxListed = 12;
        private const string PixelArtRoot = "Assets/ThirdParty/TinySwords_CC0/";

        /// <summary>Сканує всі об'єкти відкритих сцен (разом з неактивними) і друкує звіт «категорія: кількість + перелік».</summary>
        public static void Run()
        {
            var report = new SortedDictionary<string, List<string>>
            {
                { "1 Default-Material", new List<string>() },
                { "2 Частинки білі/сірі без тонування", new List<string>() },
                { "3 Image без спрайта, колір не з палітри", new List<string>() },
                { "4 TMP з дефолтним шрифтом", new List<string>() },
                { "5 Піксель-арт Tiny Swords не Point", new List<string>() },
                { "6 Текст не влазить у рамку", new List<string>() }
            };
            CheckRenderers(report);
            CheckImages(report["3 Image без спрайта, колір не з палітри"]);
            CheckTexts(report["4 TMP з дефолтним шрифтом"], report["6 Текст не влазить у рамку"]);
            var sb = new StringBuilder("VisualAudit:\n");
            int total = 0;
            foreach (var kv in report)
            {
                total += kv.Value.Count;
                sb.Append(kv.Key).Append(": ").Append(kv.Value.Count).Append('\n');
                for (int i = 0; i < kv.Value.Count && i < MaxListed; i++)
                {
                    sb.Append("    ").Append(kv.Value[i]).Append('\n');
                }
            }
            sb.Append("Порушень усього: ").Append(total);
            Debug.Log(sb.ToString());
        }

        private static void CheckRenderers(SortedDictionary<string, List<string>> report)
        {
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                Material m = r.sharedMaterial;
                if (m == null || m.name == "Default-Material")
                {
                    report["1 Default-Material"].Add(PathOf(r.transform));
                }
                if (r is SpriteRenderer sr && sr.sprite != null)
                {
                    string path = AssetDatabase.GetAssetPath(sr.sprite.texture);
                    if (path.StartsWith(PixelArtRoot) && sr.sprite.texture.filterMode != FilterMode.Point)
                    {
                        report["5 Піксель-арт Tiny Swords не Point"].Add(PathOf(r.transform) + " (" + path + ")");
                    }
                }
            }
            foreach (ParticleSystem ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include))
            {
                Color c = ps.main.startColor.color;
                bool gray = Mathf.Abs(c.r - c.g) < 0.03f && Mathf.Abs(c.g - c.b) < 0.03f && ps.main.startColor.mode == ParticleSystemGradientMode.Color;
                // Кадри Tiny Swords (вогонь, вибух) мають власні кольори: білий startColor їх не тонує — свідомий вибір, не порушення.
                ParticleSystem.TextureSheetAnimationModule sheet = ps.textureSheetAnimation;
                bool ownColors = sheet.enabled && sheet.mode == ParticleSystemAnimationMode.Sprites && sheet.spriteCount > 0
                    && AssetDatabase.GetAssetPath(sheet.GetSprite(0)).StartsWith(PixelArtRoot);   // шлях спрайта, а не текстури: у Play текстура — сторінка атласа
                if (gray && !ownColors)
                {
                    report["2 Частинки білі/сірі без тонування"].Add(PathOf(ps.transform));
                }
            }
        }

        private static void CheckImages(List<string> list)
        {
            foreach (Image img in Object.FindObjectsByType<Image>(FindObjectsInactive.Include))
            {
                if (img.sprite == null && img.color.a > 0.01f && !IsPaletteColor(img.color))
                {
                    list.Add(PathOf(img.transform) + " #" + ColorUtility.ToHtmlStringRGBA(img.color));
                }
            }
        }

        private static void CheckTexts(List<string> defaults, List<string> overflow)
        {
            foreach (TMP_Text t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
            {
                if (t.font == null || t.font.name.StartsWith("LiberationSans"))
                {
                    defaults.Add(PathOf(t.transform));
                }
                if (string.IsNullOrEmpty(t.text))
                {
                    continue;
                }
                t.ForceMeshUpdate(true);
                Rect rect = t.rectTransform.rect;
                bool wider = t.textWrappingMode == TextWrappingModes.NoWrap && t.preferredWidth > rect.width + 1f;
                bool taller = t.preferredHeight > rect.height + 1f && !t.enableAutoSizing;
                wider |= t.textBounds.size.x > rect.width + 1f;     // видимі гліфи ширші за власну рамку (одне довге слово при auto-size)
                if (!(t.isTextOverflowing || wider || taller) && OutsideParent(t))
                {
                    overflow.Add(PathOf(t.transform) + " «" + t.text + "» виходить за межі батьківського елемента");
                }
                else if (t.isTextOverflowing || wider || taller)
                {
                    overflow.Add(PathOf(t.transform) + " «" + t.text + "» " + t.preferredWidth.ToString("F0") + "×" + t.preferredHeight.ToString("F0")
                        + " у " + rect.width.ToString("F0") + "×" + rect.height.ToString("F0"));
                }
            }
        }

        // Видимі гліфи (textBounds) по X виходять за батьківський RectTransform або заходять на його 9-slice бордюр (картка, кнопка) — текст візуально обрізано рамкою.
        private static bool OutsideParent(TMP_Text t)
        {
            if (!(t.transform.parent is RectTransform parent) || t.textBounds.size.x <= 0f)
            {
                return false;
            }
            var corners = new Vector3[4];
            parent.GetWorldCorners(corners);
            float left = corners[0].x;
            float right = corners[2].x;
            // 9-slice рамка батька (картка, кнопка) — текст не має заходити на бордюр: внутрішня межа = край − border / pixelsPerUnit.
            Image frame = parent.GetComponent<Image>();
            if (frame != null && frame.sprite != null && frame.type == Image.Type.Sliced)
            {
                float ppu = frame.pixelsPerUnit * frame.pixelsPerUnitMultiplier;
                float scale = parent.lossyScale.x;
                left += frame.sprite.border.x / ppu * scale;
                right -= frame.sprite.border.z / ppu * scale;
            }
            float min = t.transform.TransformPoint(t.textBounds.min).x;
            float max = t.transform.TransformPoint(t.textBounds.max).x;
            float eps = (corners[2].x - corners[0].x) * 0.01f;
            return min < left - eps || max > right + eps;
        }

        // Колір вважається «з палітри», якщо RGB близький до одного з кольорів GamePalette (затемнення — Ink з будь-якою прозорістю).
        private static bool IsPaletteColor(Color c)
        {
            Color[] palette =
            {
                GamePalette.Water, GamePalette.Foam, GamePalette.Grass, GamePalette.GrassShade, GamePalette.Path, GamePalette.Foliage,
                GamePalette.Player, GamePalette.PlayerLight, GamePalette.Enemy, GamePalette.EnemyLight, GamePalette.Parchment, GamePalette.Wood,
                GamePalette.WoodDark, GamePalette.Gold, GamePalette.Energy, GamePalette.Ink, GamePalette.TextDark, GamePalette.TextLight,
                GamePalette.Damage, GamePalette.Heal
            };
            foreach (Color p in palette)
            {
                if (Mathf.Abs(p.r - c.r) < 0.04f && Mathf.Abs(p.g - c.g) < 0.04f && Mathf.Abs(p.b - c.b) < 0.04f)
                {
                    return true;
                }
            }
            return false;
        }

        private static string PathOf(Transform t)
        {
            string path = t.name;
            while (t.parent != null)
            {
                t = t.parent;
                path = t.name + "/" + path;
            }
            return path;
        }
    }
}
