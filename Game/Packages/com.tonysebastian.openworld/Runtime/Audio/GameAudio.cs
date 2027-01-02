using OpenWorld.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Audio;

namespace OpenWorld.Audio
{
    /// <summary>
    /// The game's mixing desk. Every sound plays into one of the mixer's groups (Music, SFX, Ambience, Voice, UI); the volume sliders in
    /// Settings move those groups, never individual sounds. Also plays the menu's click.
    /// </summary>
    public sealed partial class GameAudio : MonoBehaviour
    {
        [SerializeField]
        AudioMixer _mixer;

        [SerializeField]
        AudioMixerGroup _ui;

        [AutoStaticsCleanup]
        static GameAudio s_desk;

        AudioSource _uiSource;
        AudioClip _click;

        public void Configure(AudioMixer mixer, AudioMixerGroup ui)
        {
            _mixer = mixer;
            _ui = ui;
        }

        // Start, not Awake: a mixer ignores values set before its first update.
        void Start()
        {
            ApplyVolumes();
            GameSettings.Changed += ApplyVolumes;
            _uiSource = gameObject.AddComponent<AudioSource>();
            _uiSource.outputAudioMixerGroup = _ui;
            _uiSource.playOnAwake = false;
            _uiSource.spatialBlend = 0f;
            _uiSource.ignoreListenerPause = true; // menus are used while the world's sound is paused
            _click = MakeClick();
            s_desk = this;
        }

        void OnDestroy() => GameSettings.Changed -= ApplyVolumes;

        void ApplyVolumes()
        {
            if (!_mixer)
            {
                return;
            }

            _mixer.SetFloat("MasterVolume", Decibels(GameSettings.MasterVolume));
            _mixer.SetFloat("SfxVolume", Decibels(GameSettings.EffectsVolume));
            _mixer.SetFloat("AmbienceVolume", Decibels(GameSettings.NatureVolume));
            _mixer.SetFloat("MusicVolume", Decibels(GameSettings.MusicVolume));
        }

        /// <summary>
        /// Slider position (0 to 1) to mixer gain. Squared first, so loudness changes evenly along the slider instead of all in the
        /// bottom fifth; zero is silence.
        /// </summary>
        public static float Decibels(float slider)
        {
            float gain = Mathf.Clamp01(slider);
            gain *= gain;
            return gain <= 0.0001f ? -80f : 20f * Mathf.Log10(gain);
        }

        /// <summary>A button of a menu was pressed.</summary>
        public static void Click()
        {
            if (s_desk && s_desk._uiSource)
            {
                s_desk._uiSource.PlayOneShot(s_desk._click, 0.5f);
            }
        }

        // A short soft tick: two decaying partials, 45 ms.
        static AudioClip MakeClick()
        {
            int rate = AudioSettings.outputSampleRate;
            int n = rate * 45 / 1000;
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float fade = Mathf.Exp(-t * 90f) * Mathf.Min(1f, i / 24f);
                data[i] = (Mathf.Sin(2f * Mathf.PI * 1320f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 1980f * t) * 0.25f) * fade * 0.5f;
            }
            var clip = AudioClip.Create("UI_Click", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
