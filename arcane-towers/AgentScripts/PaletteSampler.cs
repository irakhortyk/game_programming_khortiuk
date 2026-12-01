// ============================================================
// Клас: PaletteSampler
// Відповідальність: друкує домінантні кольори (hex, частка непрозорих пікселів) ключових спрайтів Tiny Swords — джерело hex для docs/ART-BIBLE.md (E8-T1).
// Хто викликає / від чого залежить: агент: `unity command script run --file AgentScripts/PaletteSampler.cs --entry ArcaneTowers.AgentScripts.PaletteSampler.Run`.
//   Читає PNG з диска (не змінює імпорт); квантування по 16 рівнів на канал. Без Play.
// Ключові правила GDD: —
// ============================================================
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace ArcaneTowers.AgentScripts
{
    public static class PaletteSampler
    {
        private const string Ts = "Assets/ThirdParty/TinySwords_CC0/";
        private static readonly string[] Files =
        {
            "Terrain/Ground/Tilemap_Flat.png", "Terrain/Water/Water.png", "Terrain/Water/Foam/Foam.png",
            "Factions/Knights/Buildings/Tower/Tower_Blue.png", "Factions/Knights/Buildings/Tower/Tower_Red.png",
            "UI/Banners/Carved_9Slides.png", "UI/Ribbons/Ribbon_Yellow_3Slides.png", "UI/Buttons/Button_Blue_9Slides.png",
            "Resources/Trees/Tree.png", "Terrain/Ground/Shadows.png"
        };

        /// <summary>Для кожного файлу — 6 найчастіших квантованих кольорів непрозорих пікселів.</summary>
        public static void Run()
        {
            var sb = new StringBuilder("PaletteSampler:\n");
            foreach (string f in Files)
            {
                var tex = new Texture2D(2, 2);
                tex.LoadImage(File.ReadAllBytes(Ts + f));
                var counts = new Dictionary<int, int>();
                var sums = new Dictionary<int, Vector3>();
                int total = 0;
                foreach (Color32 c in tex.GetPixels32())
                {
                    if (c.a < 200) continue;
                    int key = (c.r >> 4) << 8 | (c.g >> 4) << 4 | (c.b >> 4);
                    counts.TryGetValue(key, out int n);
                    counts[key] = n + 1;
                    sums.TryGetValue(key, out Vector3 s);
                    sums[key] = s + new Vector3(c.r, c.g, c.b);
                    total++;
                }
                sb.Append(f).Append(" (").Append(total).Append(" px): ");
                foreach (var kv in counts.OrderByDescending(k => k.Value).Take(6))
                {
                    Vector3 avg = sums[kv.Key] / kv.Value;
                    var col = new Color32((byte)avg.x, (byte)avg.y, (byte)avg.z, 255);
                    sb.Append('#').Append(ColorUtility.ToHtmlStringRGB(col)).Append(' ').Append((100f * kv.Value / total).ToString("F0")).Append("%  ");
                }
                sb.Append('\n');
                Object.DestroyImmediate(tex);
            }
            Debug.Log(sb.ToString());
        }
    }
}
