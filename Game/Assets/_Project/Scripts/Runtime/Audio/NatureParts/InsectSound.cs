using Idukki.Rules.Nature;
using UnityEngine;

namespace Idukki.Audio
{
    /// <summary>Crickets and cicadas: by day they drift in and out, after sunset they are the sound of the hills (the rule: HillsChorus).</summary>
    sealed class InsectSound
    {
        readonly AudioSource _voice;
        readonly AudioClip[] _clips;
        readonly WildlifeSchedule _dice;
        readonly PassingSound _visit;

        public InsectSound(AudioSource voice, AudioClip[] clips, WildlifeSchedule dice)
        {
            _voice = voice;
            _voice.loop = true;
            _clips = clips;
            _dice = dice;
            _visit = NatureSound.Crickets(dice);
        }

        public void Step(float night, float dt)
        {
            _visit.Tick(dt);
            _voice.volume = HillsChorus.Insects(_visit.Level, night, Mathf.PerlinNoise(Time.time * 0.07f, 9.1f));
            bool heard = HillsChorus.InsectsAreOut(_visit.Level, night);
            if (heard == _voice.isPlaying)
            {
                return;
            }

            if (heard)
            {
                Begin();
            }
            else
            {
                _voice.Stop();
            }
        }

        // Another recording each time, and not from its beginning.
        void Begin()
        {
            _voice.clip = _clips[(int)(_dice.Random01() * _clips.Length)];
            _voice.time = _dice.Random01() * _voice.clip.length * 0.9f;
            _voice.Play();
        }
    }
}
