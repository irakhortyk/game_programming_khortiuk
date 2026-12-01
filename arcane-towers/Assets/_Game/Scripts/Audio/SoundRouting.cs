// ============================================================
// Клас: SoundRouting
// Відповідальність: чисті правила «подія → SoundId» і класифікація звуків: який звук на удар (ближній юніт / дальній юніт / башта), на заклинання
//   (запуск чи спрацювання), на результат матчу; які звуки йдуть у групу UI, які критичні (не можна пропускати, коли голосів бракує);
//   стерео-панорама за x позиції. Без Unity-об'єктів, щоб тестувати без сцени.
// Хто викликає / від чого залежить: AudioManager; SoundRoutingTests. Читає Unit.Data.isRanged і тип Tower.
// Ключові правила GDD: §10 — звуки пострілів, влучань, заклинань, руйнування; §Р4 — арена 18 завширшки (x ∈ [−9; 9]).
// ============================================================
using ArcaneTowers.Buildings;
using ArcaneTowers.Cards;
using ArcaneTowers.Match;
using ArcaneTowers.Units;
using UnityEngine;

namespace ArcaneTowers.Audio
{
    public static class SoundRouting
    {
        public const float HalfArenaWidth = 9f;   // §Р4
        public const float MaxPan = 0.5f;         // легке панорамування, не повне

        /// <summary>Звук атаки за типом атакувальника: ближній юніт → удар, дальній → постріл стріли, башта → постріл башти; інше → null.</summary>
        public static SoundId? ForAttack(object attacker)
        {
            if (attacker is Unit unit) return unit.Data.isRanged ? SoundId.ArrowShot : SoundId.MeleeHit;
            if (attacker is Tower) return SoundId.TowerShot;
            return null;
        }

        /// <summary>Запуск заклинання: лише куля має звук старту (летить); спрацювання: вибух або лікування.</summary>
        public static SoundId? ForSpell(SpellEffect effect, bool resolved)
        {
            if (effect == SpellEffect.Damage) return resolved ? SoundId.FireballExplode : SoundId.FireballCast;
            return resolved ? SoundId.Heal : (SoundId?)null;
        }

        public static SoundId? ForOutcome(MatchOutcome outcome)
        {
            switch (outcome)
            {
                case MatchOutcome.PlayerWin: return SoundId.Victory;
                case MatchOutcome.EnemyWin: return SoundId.Defeat;
                case MatchOutcome.Draw: return SoundId.Draw;
                default: return null;
            }
        }

        /// <summary>Звуки інтерфейсу й результату → група UI; решта → Combat.</summary>
        public static bool IsUi(SoundId id)
        {
            return id == SoundId.UiClick || id == SoundId.Denied || id == SoundId.CardPlayed
                || id == SoundId.Victory || id == SoundId.Defeat || id == SoundId.Draw;
        }

        /// <summary>Критичні звуки відтворюються навіть коли всі голоси зайняті (перериваючи найстаріший некритичний).</summary>
        public static bool IsCritical(SoundId id)
        {
            return id == SoundId.Victory || id == SoundId.Defeat || id == SoundId.Draw
                || id == SoundId.TowerDestroyed || id == SoundId.FireballExplode;
        }

        /// <summary>Панорама за x: −0,5 на лівому краю арени, 0 по центру, +0,5 праворуч.</summary>
        public static float Pan(float x)
        {
            return Mathf.Clamp(x / HalfArenaWidth * MaxPan, -MaxPan, MaxPan);
        }
    }
}
