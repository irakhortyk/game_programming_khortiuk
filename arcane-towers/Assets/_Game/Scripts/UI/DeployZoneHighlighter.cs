// ============================================================
// Клас: DeployZoneHighlighter
// Відповідальність: показує/ховає зони розміщення (ті самі Rect, що й DeployRules): заливка кольору гравця з контуром; видимі лише коли вибрано
//   Troop-карту. E8-T4: заливка м'яко пульсує (альфа між zoneAlphaMin і zoneAlphaMax з FeelSettings), щоб зона читалась як «сюди можна».
// Хто викликає / від чого залежить: ArenaVisualBuilder створює DeployZones (Zone_L, Zone_R з контуром) і викликає Setup; FeelBuilder → SetupFeel;
//   PlayerInputController → SetVisible. LateUpdate — дозволений виняток для view-класів.
// Ключові правила GDD: §Р4 — зони x ∈ [lane − 2,5; lane + 2,5], y ∈ [−15; −2].
// ============================================================
using ArcaneTowers.Vfx;
using UnityEngine;

namespace ArcaneTowers.UI
{
    public class DeployZoneHighlighter : MonoBehaviour
    {
        [SerializeField] private GameObject[] _zones;   // Zone_L, Zone_R — проставляє бутстрапер
        [SerializeField] private FeelSettings _feel;    // E8-T4: пульс заливки; null — без пульсу

        /// <summary>Чи зони зараз видимі.</summary>
        public bool Visible => _zones != null && _zones.Length > 0 && _zones[0].activeSelf;

        /// <summary>Запам'ятовує квадрати зон і ховає їх. Викликає бутстрапер (і тести).</summary>
        public void Setup(GameObject[] zones)
        {
            _zones = zones;
            SetVisible(false);
        }

        public void SetupFeel(FeelSettings feel)
        {
            _feel = feel;
        }

        public void SetVisible(bool visible)
        {
            foreach (GameObject zone in _zones)
            {
                zone.SetActive(visible);
            }
        }

        private void LateUpdate()
        {
            if (_feel == null || !Visible)
            {
                return;
            }
            float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * _feel.zonePulseSpeed);
            float alpha = Mathf.Lerp(_feel.zoneAlphaMin, _feel.zoneAlphaMax, k);
            foreach (GameObject zone in _zones)
            {
                SpriteRenderer fill = zone.GetComponent<SpriteRenderer>();
                Color c = fill.color;
                c.a = alpha;
                fill.color = c;
            }
        }
    }
}
