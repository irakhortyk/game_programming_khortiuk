// ============================================================
// Клас: SpriteLoop
// Відповідальність: зациклена покадрова анімація декору світу (піна, дерева, вівці, камені у воді): у LateUpdate міняє SpriteRenderer.sprite
//   за часом. Зсув фази, щоб сусідні об'єкти не рухались синхронно. Лише вигляд — логіка бою про нього не знає.
// Хто викликає / від чого залежить: WorldDecorBuilder (Editor) створює й викликає Setup; далі працює сам. LateUpdate — дозволений виняток для view-класів.
// Ключові правила GDD: §10 — живий світ без впливу на правила.
// ============================================================
using UnityEngine;

namespace ArcaneTowers.Vfx
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteLoop : MonoBehaviour
    {
        [SerializeField] private Sprite[] _frames;
        [SerializeField] private float _fps = 8f;
        [SerializeField] private float _phase;          // 0..1 — частка циклу, на яку зсунуто цей об'єкт
        [SerializeField] private SpriteRenderer _renderer;
        private int _shown = -1;

        /// <summary>Налаштування з білдера: кадри, швидкість (кадрів/с) і зсув фази 0..1. Показує кадр фази одразу (видно і в Edit mode).</summary>
        public void Setup(Sprite[] frames, float fps, float phase)
        {
            _frames = frames;
            _fps = fps;
            _phase = phase;
            _renderer = GetComponent<SpriteRenderer>();
            _renderer.sprite = frames[Mathf.FloorToInt(phase * frames.Length) % frames.Length];
        }

        private void LateUpdate()
        {
            if (_frames == null || _frames.Length == 0)
            {
                return;
            }
            // Час вигляду, не логіки: unscaledTime — світ «живе» і на екрані результату, і при ×4 швидкості не мерехтить.
            int index = Mathf.FloorToInt(Time.unscaledTime * _fps + _phase * _frames.Length) % _frames.Length;
            if (index != _shown)
            {
                _shown = index;
                _renderer.sprite = _frames[index];
            }
        }
    }
}
