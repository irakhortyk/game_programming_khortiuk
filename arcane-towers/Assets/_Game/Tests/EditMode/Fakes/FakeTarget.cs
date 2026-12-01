// ============================================================
// Клас: FakeTarget
// Відповідальність: проста тестова реалізація ITargetable з відкритими властивостями — перевіряти TargetSelector і UnitRegistry без сцени.
// Хто викликає / від чого залежить: TargetSelectorTests, UnitRegistryTests. Лише тестова збірка _Game.Tests.
// Ключові правила GDD: —
// ============================================================
using ArcaneTowers.Core;
using UnityEngine;

namespace ArcaneTowers.Tests.Fakes
{
    public class FakeTarget : ITargetable
    {
        public int InstanceId { get; set; }
        public Team Team { get; set; }
        public TargetKind Kind { get; set; }
        public Vector2 Position { get; set; }
        public float Radius { get; set; }
        public bool IsAlive { get; set; } = true;

        /// <summary>Сума отриманого урону — щоб тести бачили виклики TakeDamage.</summary>
        public float DamageTaken { get; private set; }

        public FakeTarget(int instanceId, Team team, TargetKind kind, Vector2 position, float radius = 0f)
        {
            InstanceId = instanceId;
            Team = team;
            Kind = kind;
            Position = position;
            Radius = radius;
        }

        /// <summary>Накопичує урон; життя не змінює — тести задають IsAlive напряму.</summary>
        public void TakeDamage(float amount)
        {
            DamageTaken += amount;
        }

        /// <summary>Сума отриманого лікування.</summary>
        public float HealReceived { get; private set; }

        public void Heal(float amount)
        {
            HealReceived += amount;
        }
    }
}
