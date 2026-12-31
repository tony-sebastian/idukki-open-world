using System;

namespace Idukki.Audio
{
    /// <summary>
    /// Decides when a bird calls, which bird and which recording, so that the ear never learns a pattern. Outdoors is mostly quiet:
    /// a hush with no birds at all, then a livelier while with a call here and there, both of random length. A bird calls once, or
    /// answers itself once or twice from the same tree, and is then not heard again for minutes. A recording rests far longer than
    /// that. No Unity types: tests run hours of it in a moment.
    /// </summary>
    public sealed class WildlifeSchedule
    {
        public const float ClipRestSeconds = 480f;
        public const float SpeciesRestMin = 210f;
        public const float SpeciesRestMax = 540f;

        public struct Call
        {
            public int Species;
            public int Clip;
            public bool SamePlace;
        } // SamePlace: the same bird again, from where it was

        /// <summary>What is about: trees, houses, water, each 0 to 1. Decides which birds are heard.</summary>
        public float Forest { get; set; } = 0.6f;
        public float Village { get; set; } = 0.6f;
        public float Water { get; set; } = 0.3f;

        readonly WildlifeSpecies[] _species;
        readonly float[][] _clipReady;
        readonly float[] _speciesReady;
        uint _random;
        float _now;
        float _next;
        float _moodEnds;
        bool _lively;
        int _bird = -1;
        int _again;

        /// <param name="clips">Number of recordings of each species, in the order of <paramref name="species"/>.</param>
        public WildlifeSchedule(WildlifeSpecies[] species, int[] clips, uint seed)
        {
            _species = species;
            _speciesReady = new float[species.Length];
            _clipReady = Array.ConvertAll(clips, n => new float[n]);
            _random = seed == 0u ? 1u : seed;
            for (int i = 0; i < 8; i++)
            {
                Random01();
            }

            _lively = true;
            _moodEnds = Between(30f, 60f);
            _next = Between(3f, 9f);
        }

        public float Random01()
        {
            _random ^= _random << 13;
            _random ^= _random >> 17;
            _random ^= _random << 5;
            return (_random & 0xFFFFFF) / 16777216f;
        }

        public float Between(float a, float b) => a + (b - a) * Random01();

        /// <summary>Moves time on; true when a bird calls now.</summary>
        public bool Tick(float seconds, out Call call)
        {
            call = default;
            _now += seconds;
            if (_now < _next)
            {
                return false;
            }

            if (_again > 0)
            {
                _again--;
                int clip = FreshClip(_bird);
                if (clip >= 0)
                {
                    call = Take(_bird, clip, true);
                    return true;
                }
                _again = 0;
            }
            if (_now >= _moodEnds)
            {
                _lively = !_lively;
                _moodEnds = _now + (_lively ? Between(25f, 80f) : Between(30f, 110f));
                if (!_lively)
                {
                    _next = _moodEnds;
                    return false;
                }
            }
            int bird = Pick();
            if (bird < 0)
            {
                _next = _now + Between(5f, 15f);
                return false;
            }
            _again =
                Random01() < 0.55f ? 0
                : Random01() < 0.7f ? 1
                : 2;
            call = Take(bird, FreshClip(bird), false);
            return true;
        }

        Call Take(int bird, int clip, bool samePlace)
        {
            _bird = bird;
            _clipReady[bird][clip] = _now + ClipRestSeconds * Between(1f, 1.6f);
            _speciesReady[bird] = _now + Between(SpeciesRestMin, SpeciesRestMax);
            // The wait counts from the start of a call, and calls run to six seconds. Squaring makes most waits short and a few long.
            float r = Random01();
            _next = _now + (_again > 0 ? Between(6f, 13f) : 6f + 20f * r * r);
            return new Call
            {
                Species = bird,
                Clip = clip,
                SamePlace = samePlace,
            };
        }

        int Pick()
        {
            float total = 0f;
            for (int i = 0; i < _species.Length; i++)
            {
                if (_now >= _speciesReady[i] && FreshClip(i) >= 0)
                {
                    total += _species[i].Commonness * _species[i].Likes(Forest, Village, Water);
                }
            }

            float roll = Random01() * total;
            int last = -1;
            for (int i = 0; i < _species.Length; i++)
            {
                if (_now < _speciesReady[i] || FreshClip(i) < 0)
                {
                    continue;
                }

                last = i;
                roll -= _species[i].Commonness * _species[i].Likes(Forest, Village, Water);
                if (roll <= 0f)
                {
                    return i;
                }
            }
            return last;
        }

        // The recording that has rested longest, or -1 when all of this bird's are still resting.
        int FreshClip(int bird)
        {
            float[] ready = _clipReady[bird];
            int best = -1;
            for (int i = 0; i < ready.Length; i++)
            {
                if (_now >= ready[i] && (best < 0 || ready[i] < ready[best]))
                {
                    best = i;
                }
            }

            return best;
        }
    }

    /// <summary>
    /// A background sound that comes and goes: silent for a long while, rises so slowly that nobody notices it start, stays a little,
    /// sinks away. For crickets, which are lovely for half a minute and maddening for ten.
    /// </summary>
    public sealed class PassingSound
    {
        readonly WildlifeSchedule _dice;
        readonly float _restMin;
        readonly float _restMax;
        readonly float _stayMin;
        readonly float _stayMax;
        readonly float _fade;
        float _at;
        float _rest;
        float _stay;
        public int Visits { get; private set; }
        public float Level { get; private set; }

        public PassingSound(WildlifeSchedule dice, float restMin, float restMax, float stayMin, float stayMax, float fadeSeconds)
        {
            _dice = dice;
            _restMin = restMin;
            _restMax = restMax;
            _stayMin = stayMin;
            _stayMax = stayMax;
            _fade = fadeSeconds;
            Plan();
            _rest *= 0.5f;
        }

        void Plan()
        {
            _at = 0f;
            _rest = _dice.Between(_restMin, _restMax);
            _stay = _dice.Between(_stayMin, _stayMax);
        }

        public float Tick(float seconds)
        {
            _at += seconds;
            float t = _at - _rest;
            if (t >= _stay + 2f * _fade)
            {
                Plan();
                Visits++;
                t = -1f;
            }
            float x = Math.Max(0f, Math.Min(1f, Math.Min(t, _stay + 2f * _fade - t) / _fade));
            return Level = x * x * (3f - 2f * x);
        }
    }
}
