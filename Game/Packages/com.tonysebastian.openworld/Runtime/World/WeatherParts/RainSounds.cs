using OpenWorld.Rules.World;
using UnityEngine;
using UnityEngine.Audio;

namespace OpenWorld.World
{
    /// <summary>The sound of rain: light, heavy, and on a roof over one's head, each as loud as the rule says and never coming or going at once.</summary>
    sealed class RainSounds
    {
        const float Loudest = 0.8f;
        const float ComesInASecond = 0.7f;

        readonly AudioSource[] _sounds;

        public RainSounds(Transform parent, AudioMixerGroup group, params AudioClip[] lightHeavyRoof)
        {
            _sounds = System.Array.ConvertAll(lightHeavyRoof, clip => Make(parent, group, clip));
        }

        public bool Heard => _sounds[0].volume > 0f;

        public void Step(float rain, float roof, bool quiet)
        {
            float share = quiet ? 0f : Loudest;
            Play(_sounds[0], RainFall.LightSound(rain, roof) * share);
            Play(_sounds[1], RainFall.HeavySound(rain, roof) * share);
            Play(_sounds[2], RainFall.RoofSound(rain, roof) * share);
        }

        static AudioSource Make(Transform parent, AudioMixerGroup group, AudioClip clip)
        {
            var sound = new GameObject("Rain").AddComponent<AudioSource>();
            sound.transform.SetParent(parent, false);
            sound.clip = clip;
            sound.loop = true;
            sound.playOnAwake = false;
            sound.spatialBlend = 0f;
            sound.volume = 0f;
            sound.outputAudioMixerGroup = group;
            return sound;
        }

        static void Play(AudioSource sound, float volume)
        {
            sound.volume = Mathf.MoveTowards(sound.volume, volume, Time.unscaledDeltaTime * ComesInASecond);
            bool heard = sound.volume > 0f;
            if (heard == sound.isPlaying)
            {
                return;
            }

            if (!heard)
            {
                sound.Stop();
                return;
            }

            sound.time = Random.value * sound.clip.length * 0.9f;
            sound.Play();
        }
    }
}
