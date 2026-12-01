// ============================================================
// Клас: AudioManager
// Відповідальність: представлення звуку: пул 16 AudioSource (групи Combat/UI мікшера), Play(id, pos) — випадковий варіант (System.Random із seed),
//   гучність і pitch ±jitter з SoundEntry, стерео-панорама за x; обмеження накладання через VoiceLimiter (maxSimultaneous, minInterval, 16 голосів),
//   критичний звук при заповненому пулі перериває найстаріший некритичний. Слухає GameEvents, PlayerInputController.PlayRejected (Denied) і
//   UIManager.ButtonClicked (UiClick). Без нього гра працює (headless). Логіка AudioManager не викликає — лише події.
// Хто викликає / від чого залежить: ArenaBootstrapper → Setup(library, combat, ui); ArenaInstaller.Start → Init(input, ui, seed) після GameEvents.ClearAll.
//   SoundRouting (подія → SoundId), VoiceLimiter, SoundLibrary. LateUpdate (дозволений виняток для view-класів) звільняє голоси, що дограли.
// Ключові правила GDD: §10 — звуки ключових подій без какофонії; §Р3 — логіка не знає про звук.
// ============================================================
using System.Collections.Generic;
using ArcaneTowers.Buildings;
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.Match;
using ArcaneTowers.UI;
using UnityEngine;
using UnityEngine.Audio;

namespace ArcaneTowers.Audio
{
    public class AudioManager : MonoBehaviour
    {
        private struct Voice
        {
            public AudioSource Source;
            public SoundId Id;
            public float StartedAt;
        }

        [SerializeField] private SoundLibrary _library;
        [SerializeField] private AudioMixerGroup _combatGroup;
        [SerializeField] private AudioMixerGroup _uiGroup;

        private readonly List<Voice> _voices = new List<Voice>(VoiceLimiter.TotalVoices);   // зайняті голоси
        private readonly Stack<AudioSource> _free = new Stack<AudioSource>();
        private readonly VoiceLimiter _limiter = new VoiceLimiter();
        private System.Random _rng;
        private PlayerInputController _input;
        private UIManager _ui;

        /// <summary>Скільки голосів звучить зараз і пік за матч (debug-панель, тести).</summary>
        public int ActiveVoices => _limiter.ActiveTotal;
        public int PeakVoices { get; private set; }

        public void Setup(SoundLibrary library, AudioMixerGroup combat, AudioMixerGroup ui)
        {
            _library = library;
            _combatGroup = combat;
            _uiGroup = ui;
        }

        /// <summary>Створює пул AudioSource і підписується на події. Викликати після GameEvents.ClearAll.</summary>
        public void Init(PlayerInputController input, UIManager ui, int seed)
        {
            _rng = new System.Random(seed);
            _input = input;
            _ui = ui;
            while (_free.Count + _voices.Count < VoiceLimiter.TotalVoices)
            {
                _free.Push(CreateSource(_free.Count));
            }
            Unsubscribe();
            GameEvents.CardPlayed += OnCardPlayed;
            GameEvents.UnitSpawned += OnUnitSpawned;
            GameEvents.AttackPerformed += OnAttack;
            GameEvents.ProjectileHit += OnProjectileHit;
            GameEvents.SpellCast += OnSpellCast;
            GameEvents.SpellResolved += OnSpellResolved;
            GameEvents.TowerDestroyed += OnTowerDestroyed;
            GameEvents.UnitDied += OnUnitDied;
            GameEvents.MatchEnded += OnMatchEnded;
            if (_input != null) _input.PlayRejected += OnPlayRejected;
            if (_ui != null) _ui.ButtonClicked += OnButtonClicked;
        }

        private void OnDestroy()
        {
            Unsubscribe();
        }

        /// <summary>Відтворює звук події; pos — для панорами (null — по центру). Повертає true, якщо звук запущено.</summary>
        public bool Play(SoundId id, Vector2? pos)
        {
            if (_library == null) return false;
            SoundEntry entry = _library.Get(id);
            if (entry == null || entry.variants == null || entry.variants.Length == 0) return false;
            float now = Time.time;
            if (!_limiter.CanPlay(id, entry.maxSimultaneous, entry.minInterval, now))
            {
                if (!(_limiter.IsFull && SoundRouting.IsCritical(id))) return false;
                StopOldestNonCritical();
                if (_limiter.IsFull) return false;
            }
            AudioSource source = _free.Count > 0 ? _free.Pop() : null;
            if (source == null) return false;
            source.clip = entry.variants[_rng.Next(entry.variants.Length)];
            source.volume = entry.volume;
            source.pitch = 1f + (float)(_rng.NextDouble() * 2.0 - 1.0) * entry.pitchJitter;
            source.panStereo = pos.HasValue ? SoundRouting.Pan(pos.Value.x) : 0f;
            source.outputAudioMixerGroup = SoundRouting.IsUi(id) ? _uiGroup : _combatGroup;
            source.Play();
            _voices.Add(new Voice { Source = source, Id = id, StartedAt = now });
            _limiter.OnStarted(id, now);
            if (_limiter.ActiveTotal > PeakVoices) PeakVoices = _limiter.ActiveTotal;
            return true;
        }

        // Голоси, що дограли, повертаються в пул (перевірка раз на кадр — дешевше за корутину на кожен звук).
        private void LateUpdate()
        {
            for (int i = _voices.Count - 1; i >= 0; i--)
            {
                if (_voices[i].Source.isPlaying) continue;
                Release(i);
            }
        }

        private void Release(int index)
        {
            Voice v = _voices[index];
            v.Source.Stop();
            _limiter.OnFinished(v.Id);
            _free.Push(v.Source);
            _voices.RemoveAt(index);
        }

        private void StopOldestNonCritical()
        {
            int oldest = -1;
            for (int i = 0; i < _voices.Count; i++)
            {
                if (SoundRouting.IsCritical(_voices[i].Id)) continue;
                if (oldest < 0 || _voices[i].StartedAt < _voices[oldest].StartedAt) oldest = i;
            }
            if (oldest >= 0) Release(oldest);
        }

        private AudioSource CreateSource(int index)
        {
            var go = new GameObject("Voice_" + index);
            go.transform.SetParent(transform);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;   // 2D: панорама вручну через panStereo
            return source;
        }

        private void Unsubscribe()
        {
            GameEvents.CardPlayed -= OnCardPlayed;
            GameEvents.UnitSpawned -= OnUnitSpawned;
            GameEvents.AttackPerformed -= OnAttack;
            GameEvents.ProjectileHit -= OnProjectileHit;
            GameEvents.SpellCast -= OnSpellCast;
            GameEvents.SpellResolved -= OnSpellResolved;
            GameEvents.TowerDestroyed -= OnTowerDestroyed;
            GameEvents.UnitDied -= OnUnitDied;
            GameEvents.MatchEnded -= OnMatchEnded;
            if (_input != null) _input.PlayRejected -= OnPlayRejected;
            if (_ui != null) _ui.ButtonClicked -= OnButtonClicked;
        }

        private void OnCardPlayed(Team team, CardData card, Vector2 point) => Play(SoundId.CardPlayed, point);
        private void OnUnitSpawned(ITargetable unit) => Play(SoundId.Deploy, unit.Position);
        private void OnProjectileHit(Vector2 point, ITargetable target) => Play(SoundId.ArrowHit, point);
        private void OnTowerDestroyed(Tower tower) => Play(SoundId.TowerDestroyed, tower.Position);
        private void OnUnitDied(ITargetable unit) => Play(SoundId.UnitDeath, unit.Position);
        private void OnPlayRejected(PlayResult result) => Play(SoundId.Denied, null);
        private void OnButtonClicked() => Play(SoundId.UiClick, null);

        private void OnAttack(object attacker, ITargetable target)
        {
            SoundId? id = SoundRouting.ForAttack(attacker);
            if (id.HasValue) Play(id.Value, attacker is ITargetable a ? a.Position : target.Position);
        }

        private void OnSpellCast(SpellData spell, Team caster, Vector2 point)
        {
            SoundId? id = SoundRouting.ForSpell(spell.effect, false);
            if (id.HasValue) Play(id.Value, point);
        }

        private void OnSpellResolved(SpellData spell, Team caster, Vector2 point, int hits)
        {
            SoundId? id = SoundRouting.ForSpell(spell.effect, true);
            if (id.HasValue) Play(id.Value, point);
        }

        private void OnMatchEnded(MatchOutcome outcome)
        {
            SoundId? id = SoundRouting.ForOutcome(outcome);
            if (id.HasValue) Play(id.Value, null);
        }
    }
}
