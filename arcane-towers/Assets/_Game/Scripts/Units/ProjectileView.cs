// ============================================================
// Клас: ProjectileView
// Відповідальність: повертає спрайт снаряда (кадр стріли Tiny Swords Arrow_0_0 дивиться праворуч) за напрямком польоту: щокадру бере зсув
//   позиції батька і ставить кут atan2. Лише візуал.
// Хто викликає / від чого залежить: UnitFactory.SpawnProjectile додає на дочірній «View» снаряда; читає transform батька (Projectile).
//   LateUpdate — дозволений виняток для view-класів.
// Ключові правила GDD: — (E4-T7: снаряди обертаються за напрямком).
// ============================================================
using UnityEngine;

namespace ArcaneTowers.Units
{
    public class ProjectileView : MonoBehaviour
    {
        private const float SpriteUpOffset = 0f;     // кадр Arrow_0_0 дивиться праворуч — збігається з віссю x, від якої рахує atan2
        private const float MinMoveSqr = 0.000001f;

        private Vector2 _lastPos;
        private bool _hasLast;

        private void LateUpdate()
        {
            Vector2 pos = transform.parent != null ? (Vector2)transform.parent.position : (Vector2)transform.position;
            if (_hasLast)
            {
                Vector2 delta = pos - _lastPos;
                if (delta.sqrMagnitude > MinMoveSqr)
                {
                    transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg + SpriteUpOffset);
                }
            }
            _lastPos = pos;
            _hasLast = true;
        }
    }
}
