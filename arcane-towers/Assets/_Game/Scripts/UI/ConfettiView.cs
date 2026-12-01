// ============================================================
// Клас: ConfettiView
// Відповідальність: конфеті перемоги (E8-T5) у uGUI: заздалегідь створені маленькі Image (кольори палітри) вилітають конусом угору з точки,
//   падають під гравітацією, крутяться й згасають за confettiLifetime. uGUI, а не ParticleSystem, бо Overlay-Canvas малюється поверх світу
//   і частинки сцени опинились би під затемненням. Розкид — System.Random з фіксованим seed (детерміновано, без UnityEngine.Random).
// Хто викликає / від чого залежить: EndScreenBuilder → Setup; EndScreenView.Show(PlayerWin) → Burst(). FeelSettings. LateUpdate — виняток для view-класів.
// Ключові правила GDD: §10 — перемога як подія.
// ============================================================
using ArcaneTowers.Vfx;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers.UI
{
    public class ConfettiView : MonoBehaviour
    {
        private const int Seed = 20261128;
        private const float ConeDegrees = 70f;          // ± від вертикалі
        private const float MaxSpin = 720f;             // град/с

        [SerializeField] private Image[] _pieces;
        [SerializeField] private FeelSettings _feel;

        private Vector2[] _velocity = new Vector2[0];
        private float[] _spin = new float[0];
        private float _age = -1f;

        public bool Playing => _age >= 0f;

        public void Setup(Image[] pieces, FeelSettings feel)
        {
            _pieces = pieces;
            _feel = feel;
            foreach (Image p in _pieces) p.gameObject.SetActive(false);
        }

        /// <summary>Усі шматочки — з центру, конусом угору.</summary>
        public void Burst()
        {
            var rng = new System.Random(Seed);
            _velocity = new Vector2[_pieces.Length];
            _spin = new float[_pieces.Length];
            for (int i = 0; i < _pieces.Length; i++)
            {
                float angle = (90f + ((float)rng.NextDouble() * 2f - 1f) * ConeDegrees) * Mathf.Deg2Rad;
                float speed = _feel.confettiSpeed * (0.5f + 0.5f * (float)rng.NextDouble());
                _velocity[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                _spin[i] = ((float)rng.NextDouble() * 2f - 1f) * MaxSpin;
                _pieces[i].rectTransform.anchoredPosition = Vector2.zero;
                _pieces[i].gameObject.SetActive(true);
            }
            _age = 0f;
        }

        private void LateUpdate()
        {
            if (_age < 0f)
            {
                return;
            }
            float dt = Time.unscaledDeltaTime;
            _age += dt;
            float alpha = 1f - UiEase.InCubic(_age / _feel.confettiLifetime);
            for (int i = 0; i < _pieces.Length; i++)
            {
                _velocity[i].y -= _feel.confettiGravity * dt;
                RectTransform rt = _pieces[i].rectTransform;
                rt.anchoredPosition += _velocity[i] * dt;
                rt.Rotate(0f, 0f, _spin[i] * dt);
                Color c = _pieces[i].color;
                c.a = alpha;
                _pieces[i].color = c;
            }
            if (_age >= _feel.confettiLifetime)
            {
                _age = -1f;
                foreach (Image p in _pieces) p.gameObject.SetActive(false);
            }
        }
    }
}
