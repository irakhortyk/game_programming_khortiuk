// ============================================================
// Клас: HudOverlapCheck
// Відповідальність: перевіряє правило арт-біблії «HUD не перекриває арену» (E8-T3): прямокутник арени (ArenaConfig, ±width/2 × ±height/2) переводиться
//   камерою в пікселі екрана; кожен видимий Graphic під HUD/BattleHud (Image, TMP) — у пікселі через GetWorldCorners (Overlay Canvas: світ = пікселі).
//   Друкує роздільність, прямокутник арени й перелік перетинів. Нічого не змінює.
// Хто викликає / від чого залежить: агент у Play: спершу роздільність Game view — `.SetResolution1080` / `.SetResolution720` / `.SetResolution1366` /
//   `.SetResolutionUltrawide` (PlayModeWindow.SetCustomRenderingResolution), кадр пізніше — `.Run`. FindAnyObjectByType дозволено (агент-скрипт).
// Ключові правила GDD: розділ UI — HUD ліворуч/праворуч/знизу на 16:9.
// ============================================================
using System.Text;
using ArcaneTowers.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers.AgentScripts
{
    public static class HudOverlapCheck
    {
        public static void SetResolution1080() { PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "E8 1920x1080"); }
        public static void SetResolution720() { PlayModeWindow.SetCustomRenderingResolution(1280, 720, "E8 1280x720"); }
        public static void SetResolution1366() { PlayModeWindow.SetCustomRenderingResolution(1366, 768, "E8 1366x768"); }
        public static void SetResolutionUltrawide() { PlayModeWindow.SetCustomRenderingResolution(2560, 1080, "E8 2560x1080"); }

        /// <summary>Друкує «HudOverlapCheck WxH: перетинів N» і перелік елементів, що заходять на арену.</summary>
        public static void Run()
        {
            ArenaConfig cfg = Object.FindAnyObjectByType<ArenaInstaller>().Context.Config;
            Camera cam = Camera.main;
            Vector3 min = cam.WorldToScreenPoint(new Vector3(-cfg.HalfWidth, -cfg.HalfHeight, 0f));
            Vector3 max = cam.WorldToScreenPoint(new Vector3(cfg.HalfWidth, cfg.HalfHeight, 0f));
            var arena = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            Transform hud = GameObject.Find("HUD/BattleHud").transform;
            var sb = new StringBuilder();
            int hits = 0;
            var corners = new Vector3[4];
            foreach (Graphic g in hud.GetComponentsInChildren<Graphic>())
            {
                if (!g.enabled || g.color.a < 0.01f) continue;
                g.rectTransform.GetWorldCorners(corners);
                var r = Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
                if (!r.Overlaps(arena)) continue;
                hits++;
                sb.Append("\n    ").Append(Path(g.transform)).Append(" ").Append(r);
            }
            Debug.Log("HudOverlapCheck " + Screen.width + "x" + Screen.height + ": арена " + arena + ", перетинів " + hits + sb);
        }

        private static string Path(Transform t)
        {
            string path = t.name;
            while (t.parent != null && t.parent.name != "HUD")
            {
                t = t.parent;
                path = t.name + "/" + path;
            }
            return path;
        }
    }
}
