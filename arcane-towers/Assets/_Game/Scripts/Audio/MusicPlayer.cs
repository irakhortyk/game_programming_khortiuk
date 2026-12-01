// ============================================================
// Клас: MusicPlayer
// Відповідальність: фонова музика через два AudioSource (A/B) у групі Music: PlayTrack(clip, fade, volume) — рівноваговий крос-фейд (Crossfade)
//   у LateUpdate по unscaled time; той самий кліп — лише плавна зміна гучності; clip = null — згасання в тишу. Слухає: MatchStarted → бойовий трек,
//   FinalMinuteStarted → трек останньої хвилини, MatchEnded → фейд-аут; у меню (матч ще Ready) — тихий трек меню. Без корутин.
// Хто викликає / від чого залежить: ArenaBootstrapper → Setup(set, group); ArenaInstaller.Start → Init(game) після GameEvents.ClearAll. MusicSet, Crossfade.
//   LateUpdate — дозволений виняток для view-класів.
// Ключові правила GDD: §10 — музика бою й останньої хвилини з плавним переходом, джингл результату (його грає AudioManager).
// ============================================================
using ArcaneTowers.Core;
using ArcaneTowers.Match;
using UnityEngine;
using UnityEngine.Audio;

namespace ArcaneTowers.Audio
{
    public class MusicPlayer : MonoBehaviour
    {
        [SerializeField] private MusicSet _set;
        [SerializeField] private AudioMixerGroup _group;

        private AudioSource _a;
        private AudioSource _b;
        private AudioSource _active;      // джерело, що звучить (або наростає)
        private bool _fading;
        private bool _sameTrack;          // лише зміна гучності активного джерела
        private float _fadeTime;
        private float _fadeDuration;
        private float _fromVolume;
        private float _targetVolume;

        public float VolumeA => _a != null ? _a.volume : 0f;
        public float VolumeB => _b != null ? _b.volume : 0f;
        public AudioClip ActiveClip => _active != null ? _active.clip : null;
        public bool IsFading => _fading;

        public void Setup(MusicSet set, AudioMixerGroup group)
        {
            _set = set;
            _group = group;
        }

        /// <summary>Створює джерела, підписується на події; якщо матч ще не стартував — тиха музика меню.</summary>
        public void Init(GameManager game)
        {
            if (_a == null)
            {
                _a = CreateSource("MusicA");
                _b = CreateSource("MusicB");
                _active = _a;
            }
            Unsubscribe();
            GameEvents.MatchStarted += OnMatchStarted;
            GameEvents.FinalMinuteStarted += OnFinalMinute;
            GameEvents.MatchEnded += OnMatchEnded;
            if (_set != null && game.State == MatchState.Ready)
            {
                PlayTrack(_set.menuTrack, _set.fade, _set.menuVolume);
            }
        }

        private void OnDestroy()
        {
            Unsubscribe();
        }

        /// <summary>Крос-фейд на clip за fade секунд до гучності volume. Той самий кліп — тільки гучність; null — у тишу.</summary>
        public void PlayTrack(AudioClip clip, float fade, float volume)
        {
            _fadeDuration = Mathf.Max(fade, 0.01f);
            _fadeTime = 0f;
            _fading = true;
            _targetVolume = volume;
            if (clip != null && _active.clip == clip && _active.isPlaying)
            {
                _sameTrack = true;
                _fromVolume = _active.volume;
                return;
            }
            _sameTrack = false;
            AudioSource next = _active == _a ? _b : _a;
            _fromVolume = _active.volume;
            next.clip = clip;
            next.volume = 0f;
            if (clip != null)
            {
                next.Play();
            }
            _active = next;
        }

        // Перехід по unscaled time: пауза/прискорення гри музику не чіпають.
        private void LateUpdate()
        {
            if (!_fading)
            {
                return;
            }
            _fadeTime += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_fadeTime / _fadeDuration);
            AudioSource old = _active == _a ? _b : _a;
            if (_sameTrack)
            {
                _active.volume = Mathf.Lerp(_fromVolume, _targetVolume, t);
            }
            else
            {
                Crossfade.Volumes(t, out float fadingOut, out float fadingIn);
                old.volume = _fromVolume * fadingOut;
                _active.volume = _targetVolume * fadingIn;
            }
            if (t < 1f)
            {
                return;
            }
            _fading = false;
            if (!_sameTrack)
            {
                old.Stop();
                old.clip = null;
            }
            if (_active.clip == null)
            {
                _active.Stop();
            }
        }

        private AudioSource CreateSource(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0f;
            source.outputAudioMixerGroup = _group;
            return source;
        }

        private void Unsubscribe()
        {
            GameEvents.MatchStarted -= OnMatchStarted;
            GameEvents.FinalMinuteStarted -= OnFinalMinute;
            GameEvents.MatchEnded -= OnMatchEnded;
        }

        private void OnMatchStarted()
        {
            if (_set != null) PlayTrack(_set.battleTrack, _set.fade, 1f);
        }

        private void OnFinalMinute()
        {
            if (_set != null) PlayTrack(_set.finalTrack, _set.fade, 1f);
        }

        private void OnMatchEnded(MatchOutcome outcome)
        {
            if (_set != null) PlayTrack(null, _set.endFade, 0f);
        }
    }
}
