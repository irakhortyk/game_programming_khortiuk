// ============================================================
// Клас: ArenaVisualBuilder
// Відповідальність: допоміжний візуал: зони розміщення з квадратів Square (DeployZones/Zone_L, Zone_R з DeployZoneHighlighter, сховані),
//   смуги HP над спорудами (HpBars/HpBar_<назва>: рамка Kenney Grey + заповнення Blue/Red button_rectangle_flat як Sliced-спрайти, число TextMeshPro 3D;
//   StructureHpBar) і спільний хелпер Quad. Сіра земля/річка/дороги замінені тайлмапом (ArenaTilemapBuilder, E4-T4). Лише Editor.
// Хто викликає / від чого залежить: ArenaBootstrapper.BuildArena. Читає ArenaConfig; SortingLayerNames; порядок споруд P_L, P_R, P_F, E_L, E_R, E_F.
// Ключові правила GDD: §Р4 — зони x ∈ [lane − 2,5; lane + 2,5], y ∈ [−15; −2]; §10 — HP споруд видно на арені.
// ============================================================
using ArcaneTowers.Buildings;
using ArcaneTowers.Core;
using ArcaneTowers.UI;
using TMPro;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public static class ArenaVisualBuilder
    {
        private static readonly Color ZoneColor = new Color(GamePalette.Foam.r, GamePalette.Foam.g, GamePalette.Foam.b, 0.15f);   // E8-T4: світла заливка (колір гравця — на контурі; бірюзова заливка читалась як вода); альфу пульсує DeployZoneHighlighter
        private const float ZoneEdge = 0.16f;              // товщина контуру зони (тайлів; E8-T7: було 0,1 — контур губився)
        private const float ZoneEdgeAlpha = 1f;
        private const float ZoneDash = 0.55f, ZoneGap = 0.3f;   // E8-T9: штрих і проміжок пунктиру зони (тайлів)
        private const float HpBarHeight = 0.6f;            // E8-T3: було 0,36 — число не читалось на 1280×720; E8-T9: 0,5 → 0,6
        private const float HpBarPadding = 0.07f;          // рамка ширша за заповнення з кожного боку
        private const float HpBarGap = 0.12f;              // від видимої верхівки споруди до смуги (E8-T7: було 0,25 від краю кадру — смуга «висіла»)
        private const float HpFontSize = 5.6f;             // TextMeshPro 3D, Russo One з обведенням: ≈ 0,55 т заввишки (E8-T9: було 4,6 — ≈ 12 px на 1080p)
        private const float HpNumberWidth = 4f;

        /// <summary>DeployZones/{Zone_L, Zone_R} — напівпрозорі прямокутники зон гравця на шарі Decor; сховані до вибору Troop-карти.</summary>
        public static DeployZoneHighlighter BuildDeployZones(ArenaConfig cfg, Sprite square)
        {
            var root = new GameObject("DeployZones");
            GameObject left = ZoneQuad("Zone_L", root.transform, cfg.playerLeftDeployZone, square);
            GameObject right = ZoneQuad("Zone_R", root.transform, cfg.playerRightDeployZone, square);
            DeployZoneHighlighter highlighter = root.AddComponent<DeployZoneHighlighter>();
            highlighter.Setup(new[] { left, right });
            return highlighter;
        }

        /// <summary>Смуги HP над спорудами (HpBars/HpBar_<назва>, шар WorldUI): ширина = слід споруди (башта/фортеця), заповнення кольору команди.
        /// Порядок масиву — як у бутстрапера: перша половина гравець, кожна третя — фортеця.</summary>
        public static StructureHpBar[] BuildHpBars(Tower[] towers, Sprite bar, TMP_FontAsset font, Material outline, float towerWidth, float fortressWidth)
        {
            Transform parent = new GameObject("HpBars").transform;
            var bars = new StructureHpBar[towers.Length];
            for (int i = 0; i < towers.Length; i++)
            {
                bool player = i < towers.Length / 2;
                bool fortress = i % 3 == 2;
                bars[i] = BuildHpBar(towers[i], parent, bar, player ? GamePalette.PlayerLight : GamePalette.Enemy, font, outline,
                    fortress ? fortressWidth : towerWidth);
            }
            return bars;
        }

        // Смуга стоїть над верхнім краєм спрайта споруди: top = bounds спрайта × масштаб View (pivot — знизу).
        // E8-T3: один сірий 9-slice Kenney для рамки й заповнення — рамка тонована чорнилом, заповнення кольором команди з GamePalette.
        // E8-T7: верх непрозорої частини — найвища вершина tight-сітки спрайта (bounds включає прозоре поле кадру).
        private static float OpaqueTop(Sprite sprite)
        {
            float top = float.MinValue;
            foreach (Vector2 v in sprite.vertices)
            {
                top = Mathf.Max(top, v.y);
            }
            return top;
        }

        private static StructureHpBar BuildHpBar(Tower tower, Transform parent, Sprite barSprite, Color fillColor, TMP_FontAsset font, Material outline, float width)
        {
            SpriteRenderer view = tower.GetComponentInChildren<SpriteRenderer>();
            float top = OpaqueTop(view.sprite) * view.transform.localScale.y;
            var root = new GameObject("HpBar_" + tower.name);
            root.transform.SetParent(parent);
            root.transform.position = (Vector2)tower.transform.position + new Vector2(0f, top + HpBarGap);
            Sliced("Frame", root.transform, barSprite, new Vector2(width + HpBarPadding * 2f, HpBarHeight + HpBarPadding * 2f), 0).color = GamePalette.Dim(0.9f);
            SpriteRenderer fillSr = Sliced("Fill", root.transform, barSprite, new Vector2(width, HpBarHeight), 1);
            fillSr.color = fillColor;
            TMP_Text number = HpNumber(root.transform, font, outline);
            StructureHpBar bar = root.AddComponent<StructureHpBar>();
            bar.Setup(tower, fillSr, number, width, HpBarHeight);
            return bar;
        }

        // 9-slice SpriteRenderer: розмір через size, межі — з імпорту спрайта (SpriteImportRules.NineSliceBorders).
        private static SpriteRenderer Sliced(string name, Transform parent, Sprite sprite, Vector2 size, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.localPosition = Vector3.zero;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = size;
            sr.sortingLayerName = SortingLayerNames.WorldUI;
            sr.sortingOrder = order;
            return sr;
        }

        private static TMP_Text HpNumber(Transform parent, TMP_FontAsset font, Material outline)
        {
            var go = new GameObject("Number");
            go.transform.SetParent(parent);
            go.transform.localPosition = Vector3.zero;
            var text = go.AddComponent<TextMeshPro>();
            text.font = font;
            text.fontSize = HpFontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.color = GamePalette.TextLight;
            text.fontSharedMaterial = outline;
            text.rectTransform.sizeDelta = new Vector2(HpNumberWidth, HpBarHeight * 2f);   // рядок Russo вищий за смугу — інакше TMP рахує переповнення
            text.sortingLayerID = SortingLayer.NameToID(SortingLayerNames.WorldUI);
            text.sortingOrder = 2;
            return text;
        }

        // Заливка (Quad) + контур з 4 тонких країв кольору гравця (9-slice Kenney заливав і середину — зона читалась як вода).
        private static GameObject ZoneQuad(string name, Transform parent, Rect zone, Sprite square)
        {
            GameObject quad = Quad(name, parent, zone.center, zone.size, ZoneColor, 0, SortingLayerNames.Decor, square);
            Color edge = new Color(GamePalette.PlayerLight.r, GamePalette.PlayerLight.g, GamePalette.PlayerLight.b, ZoneEdgeAlpha);
            Vector2 min = zone.min, max = zone.max;
            Dashes(quad.transform, square, edge, new Vector2(min.x, max.y), new Vector2(max.x, max.y));   // E8-T9: пунктир — «сюди можна», а не розмітка
            Dashes(quad.transform, square, edge, new Vector2(min.x, min.y), new Vector2(max.x, min.y));
            Dashes(quad.transform, square, edge, new Vector2(min.x, min.y), new Vector2(min.x, max.y));
            Dashes(quad.transform, square, edge, new Vector2(max.x, min.y), new Vector2(max.x, max.y));
            return quad;
        }

        // Пунктир від a до b: штрихи ZoneDash з проміжками ZoneGap, товщина ZoneEdge; кінці — завжди штрих (кути зони читаються).
        private static void Dashes(Transform parent, Sprite square, Color color, Vector2 a, Vector2 b)
        {
            float length = Vector2.Distance(a, b);
            int n = Mathf.Max(1, Mathf.RoundToInt((length + ZoneGap) / (ZoneDash + ZoneGap)));
            float step = n > 1 ? (length - ZoneDash) / (n - 1) : 0f;
            Vector2 dir = (b - a) / length;
            bool horizontal = Mathf.Abs(dir.x) > 0.5f;
            for (int i = 0; i < n; i++)
            {
                Vector2 center = a + dir * (ZoneDash * 0.5f + i * step);
                Vector2 size = horizontal ? new Vector2(ZoneDash, ZoneEdge) : new Vector2(ZoneEdge, ZoneDash);
                Quad("Dash", parent.parent, center, size, color, 1, SortingLayerNames.Decor, square).transform.SetParent(parent);   // світовий масштаб — як у колишніх країв
            }
        }

        /// <summary>Кольоровий прямокутник зі спрайта Square; розмір у world units через localScale (спрайт може бути не 1×1).</summary>
        public static GameObject Quad(string name, Transform parent, Vector2 pos, Vector2 size, Color color, int order, string layer, Sprite square)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            Vector2 unit = square.bounds.size;
            go.transform.localScale = new Vector3(size.x / unit.x, size.y / unit.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.color = color;
            sr.sortingLayerName = layer;
            sr.sortingOrder = order;
            return go;
        }
    }
}
