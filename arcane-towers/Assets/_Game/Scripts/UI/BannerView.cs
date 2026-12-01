// ============================================================
// Клас: BannerView
// Відповідальність: «момент» матчу (E8-T5) — стрічка з текстом посеред екрана: з'являється з перехлестом (OutBack, bannerIn), тримається
//   (bannerHold), зникає (bannerOut). «Бій!» на старті, «Остання хвилина — ×2 енергія» на FinalMinuteStarted. Лише вигляд, логіку не затримує.
// Хто викликає / від чого залежить: HudBuilder/MomentsBuilder → Setup; BattleHudView → Play(text). FeelSettings. LateUpdate — дозволений виняток
//   для view-класів; час unscaled (банер не залежить від швидкості гри).
// Ключові правила GDD: §10 — старт матчу й остання хвилина помітні гравцю.
// ============================================================
using ArcaneTowers.Vfx;
using TMPro;
using UnityEngine;

namespace ArcaneTowers.UI
{
    public class BannerView : MonoBehaviour
    {
        [SerializeField] private RectTransform _body;   // стрічка з текстом; масштаб анімується
        [SerializeField] private TMP_Text _text;
        [SerializeField] private FeelSettings _feel;

        private float _age = -1f;                        // < 0 — банера нема

        public bool Playing => _age >= 0f;
        public string Text => _text.text;

        public void Setup(RectTransform body, TMP_Text text, FeelSettings feel)
        {
            _body = body;
            _text = text;
            _feel = feel;
            _body.gameObject.SetActive(false);
        }

        /// <summary>Показати банер з текстом (перезапускає, якщо вже грає).</summary>
        public void Play(string text)
        {
            _text.text = text;
            _age = 0f;
            _body.localScale = Vector3.zero;
            _body.gameObject.SetActive(true);
        }

        private void LateUpdate()
        {
            if (_age < 0f)
            {
                return;
            }
            _age += Time.unscaledDeltaTime;
            float hold = _feel.bannerIn + _feel.bannerHold;
            float scale;
            if (_age < _feel.bannerIn)
            {
                scale = UiEase.OutBack(_age / _feel.bannerIn);
            }
            else if (_age < hold)
            {
                scale = 1f;
            }
            else if (_age < hold + _feel.bannerOut)
            {
                scale = 1f - UiEase.InCubic((_age - hold) / _feel.bannerOut);
            }
            else
            {
                _age = -1f;
                _body.gameObject.SetActive(false);
                return;
            }
            _body.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
