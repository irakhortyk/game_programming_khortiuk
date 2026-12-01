// ============================================================
// Клас: VolumeSettingsView
// Відповідальність: повзунки «Музика» і «Звуки» в стартовому меню: читає збережені значення (PlayerPrefs, за замовчуванням 0,8), ставить їх у повзунки
//   й у мікшер (AudioMixer.SetFloat(«MusicVol»/«SfxVol», 20·log10 v)), зберігає зміни. Лише візуал/налаштування.
// Хто викликає / від чого залежить: StartPanelBuilder → Setup(music, sfx, mixer); UIManager.Init → Init() (після Start мікшера — інакше SetFloat не діє).
//   Назви параметрів збігаються з AudioMixerBuilder (MusicVol, SfxVol). VolumeMath.
// Ключові правила GDD: §10 — керування гучністю.
// ============================================================
using ArcaneTowers.Audio;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

namespace ArcaneTowers.UI
{
    public class VolumeSettingsView : MonoBehaviour
    {
        public const string MusicKey = "MusicVol";   // = expose-параметр мікшера і ключ PlayerPrefs
        public const string SfxKey = "SfxVol";
        public const float DefaultVolume = 0.8f;

        [SerializeField] private Slider _music;
        [SerializeField] private Slider _sfx;
        [SerializeField] private AudioMixer _mixer;

        public float Music => _music.value;
        public float Sfx => _sfx.value;

        public void Setup(Slider music, Slider sfx, AudioMixer mixer)
        {
            _music = music;
            _sfx = sfx;
            _mixer = mixer;
        }

        /// <summary>Застосовує збережені гучності й підписує повзунки.</summary>
        public void Init()
        {
            Apply(MusicKey, _music, PlayerPrefs.GetFloat(MusicKey, DefaultVolume));
            Apply(SfxKey, _sfx, PlayerPrefs.GetFloat(SfxKey, DefaultVolume));
            _music.onValueChanged.AddListener(v => Apply(MusicKey, _music, v));
            _sfx.onValueChanged.AddListener(v => Apply(SfxKey, _sfx, v));
        }

        private void Apply(string key, Slider slider, float linear)
        {
            slider.SetValueWithoutNotify(linear);
            if (_mixer != null)
            {
                _mixer.SetFloat(key, VolumeMath.LinearToDecibels(linear));
            }
            PlayerPrefs.SetFloat(key, linear);
        }
    }
}
