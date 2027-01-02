using System;
using OpenWorld.Audio;
using UnityEngine;

namespace Idukki.Audio
{
    /// <summary>A few birds that can be heard at once, each from its perch; far ones fainter and duller.</summary>
    sealed class BirdVoices
    {
        const int AtOnce = 3;

        readonly AudioSource[] _birds = new AudioSource[AtOnce];
        readonly AudioLowPassFilter[] _air = new AudioLowPassFilter[AtOnce];
        readonly WildlifeBank _bank;
        readonly WildlifeSchedule _dice;
        Vector3 _perch;

        public BirdVoices(Func<string, float, AudioSource> source, WildlifeBank bank, WildlifeSchedule dice)
        {
            _bank = bank;
            _dice = dice;
            for (int i = 0; i < AtOnce; i++)
            {
                AudioSource s = _birds[i] = source("Bird " + (i + 1), 1f);
                s.rolloffMode = AudioRolloffMode.Linear;
                s.minDistance = 8f;
                s.spread = 25f;
                _air[i] = s.gameObject.AddComponent<AudioLowPassFilter>();
            }
        }

        /// <summary>One that is not calling now; -1 if all are.</summary>
        public int Free()
        {
            for (int i = 0; i < AtOnce; i++)
            {
                if (!_birds[i].isPlaying)
                {
                    return i;
                }
            }

            return -1;
        }

        public void Sing(int voice, Vector3 listener, WildlifeSchedule.Call call)
        {
            WildlifeSpecies species = WildlifeSpecies.All[call.Species];
            if (!call.SamePlace)
            {
                _perch = listener + NatureSound.Perch(species, _dice);
            }

            AudioSource s = _birds[voice];
            s.transform.position = _perch;
            s.maxDistance = species.ReachMetres;
            s.clip = _bank.Birds[call.Species].Clips[call.Clip];
            s.volume = species.Loudness * NatureSound.BirdLevel * _dice.Between(0.6f, 1f);
            s.pitch = _dice.Between(0.97f, 1.03f);
            _air[voice].cutoffFrequency = NatureSound.AirCutoff(Vector3.Distance(listener, _perch));
            s.Play();
        }
    }
}
