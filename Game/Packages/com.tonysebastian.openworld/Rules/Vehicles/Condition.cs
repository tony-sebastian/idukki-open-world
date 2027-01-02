using System;

namespace OpenWorld.Rules.Vehicles
{
    /// <summary>
    /// The state a vehicle is in: 100 as new. Blows cost health by the speed they take from it, more at the engine. Below 20 it smokes and pulls less,
    /// below 8 it barely pulls. One that smokes goes at the first, second or third further blow, by their force and by chance: it catches fire and some
    /// seconds later explodes; the wreck burns for a while and is cleared away later.
    /// </summary>
    public sealed class Condition
    {
        /// <summary>Health as new.</summary>
        public const float Full = 100f;

        /// <summary>Below this it smokes and has lost some of its pull.</summary>
        public const float Smokes = 20f;

        /// <summary>Below this the engine is failing.</summary>
        public const float Fails = 8f;

        /// <summary>A change of speed a vehicle takes without harm, in metres a second: a kerb, a nudge.</summary>
        public const float FreeSpeed = 2.2f;

        /// <summary>A blow harder than this breaks the glass.</summary>
        public const float BreaksGlassAbove = 5.5f;

        /// <summary>How far the blast of an exploding vehicle reaches, in metres.</summary>
        public const float BlastReach = 9f;

        /// <summary>How long a wreck goes on burning, in seconds.</summary>
        public const float BurnsFor = 18f;

        /// <summary>How long a wreck is left lying before it may be cleared away.</summary>
        public const float ClearAfter = 45f;

        /// <summary>The change of speed the blast gives to what stands right beside it.</summary>
        public const float BlastBlow = 9f;

        const float ShortestFire = 4f;
        const float LongestFire = 7f;
        const int LastBlow = 3; // of those after it began to smoke
        const float LightBlow = 3f; // metres a second: it may still hold
        const float HeavyBlow = 12f; // it cannot
        const float WorseAtTheEngine = 1.25f;
        const float LessElsewhere = 0.8f;
        const float PullWhenFailing = 0.45f;
        const float PullWhenSmoking = 0.8f;
        const float HarmToWhoeverIsInside = 200f;
        const float HarmAtTheBlast = 95f;

        float _burning;
        int _blowsSinceSmoke;

        /// <summary>100 as new; at 0 it burns.</summary>
        public float Health { get; private set; } = Full;

        /// <summary>It has exploded.</summary>
        public bool Wrecked { get; private set; }

        /// <summary>How long it has been a wreck, in seconds.</summary>
        public float WreckedFor { get; private set; }

        /// <summary>It is on fire and has not yet exploded.</summary>
        public bool OnFire => _burning > 0f;

        /// <summary>The wreck is still burning.</summary>
        public bool StillBurning => Wrecked && WreckedFor < BurnsFor;

        /// <summary>It has lain long enough to be cleared away, once nobody is near to see it go.</summary>
        public bool MayBeCleared => Wrecked && WreckedFor > ClearAfter;

        /// <summary>The share of its pull the engine still gives, 0 to 1.</summary>
        public float Power
        {
            get
            {
                if (Wrecked || OnFire)
                {
                    return 0f;
                }

                if (Health < Fails)
                {
                    return PullWhenFailing;
                }

                if (Health < Smokes)
                {
                    return PullWhenSmoking;
                }

                return 1f;
            }
        }

        /// <summary>
        /// Whether a knock is felt at all: by how many metres a second it changed the speed; and not while the vehicle is just being
        /// put down somewhere (<paramref name="quietFor"/>: seconds that are left of that).
        /// </summary>
        public static bool Felt(float changeOfSpeed, float quietFor) => quietFor <= 0f && changeOfSpeed >= 0.8f;

        /// <summary>Health a blow costs for the speed it takes from the vehicle, before it matters where it lands.</summary>
        public static float Cost(float changeOfSpeed)
        {
            if (changeOfSpeed <= FreeSpeed)
            {
                return 0f;
            }

            return MathF.Pow(changeOfSpeed - FreeSpeed, 1.45f) * 0.85f;
        }

        /// <summary>Health a blow costs: more at the engine, less anywhere else.</summary>
        public static float Harm(float changeOfSpeed, bool atTheEngine)
        {
            return Cost(changeOfSpeed) * (atTheEngine ? WorseAtTheEngine : LessElsewhere);
        }

        /// <summary>How hard the blast strikes at a distance, 1 beside it to 0 at its reach.</summary>
        public static float BlastAt(float metresAway)
        {
            return Maths.Clamp(1f - metresAway / BlastReach, 0f, 1f);
        }

        /// <summary>Health the blast costs a person: whoever is inside does not live; outside it falls off with the distance.</summary>
        public static float BlastHarm(float metresAway, bool inside)
        {
            if (inside)
            {
                return HarmToWhoeverIsInside;
            }

            return HarmAtTheBlast * MathF.Pow(BlastAt(metresAway), 0.8f);
        }

        /// <summary>
        /// Takes health away. At nothing it catches fire and will burn for four to seven seconds before it explodes: the chance
        /// (0 to 1) says how long. True if it caught fire just now.
        /// </summary>
        public bool Lose(float points, float chance)
        {
            if (Wrecked || points <= 0f)
            {
                return false;
            }

            Health = MathF.Max(0f, Health - points);
            if (Health > 0f || OnFire)
            {
                return false;
            }

            _burning = Maths.Lerp(ShortestFire, LongestFire, chance);
            return true;
        }

        /// <summary>
        /// A blow. While it does not smoke it never goes up, however hard it was: first comes the smoke (the owner, 2027-01-02). Smoking, the first, second or
        /// third blow sets it on fire: a hard one surely, a light one perhaps, the third always. True if it caught fire just now.
        /// </summary>
        /// <param name="chance">0 to 1.</param>
        public bool Struck(float changeOfSpeed, bool atTheEngine, float chance)
        {
            float harm = Harm(changeOfSpeed, atTheEngine);
            if (Wrecked || OnFire || harm <= 0f)
            {
                return false;
            }

            if (Health >= Smokes)
            {
                Health = MathF.Max(Fails + 1f, Health - harm);
                return false;
            }

            _blowsSinceSmoke++;
            bool goes = _blowsSinceSmoke >= LastBlow || chance < Maths.InverseLerp(LightBlow, HeavyBlow, changeOfSpeed);
            if (goes)
            {
                return Lose(Health, chance);
            }

            Health = MathF.Max(1f, Health - harm);
            return false;
        }

        /// <summary>One step of time for a vehicle that burns or is wrecked.</summary>
        public WhatBecameOfIt Step(float dt)
        {
            if (OnFire)
            {
                _burning -= dt;
                return _burning <= 0f ? WhatBecameOfIt.Explodes : WhatBecameOfIt.Nothing;
            }

            if (!Wrecked)
            {
                return WhatBecameOfIt.Nothing;
            }

            bool wasBurning = StillBurning;
            WreckedFor += dt;
            return wasBurning && !StillBurning ? WhatBecameOfIt.BurntOut : WhatBecameOfIt.Nothing;
        }

        /// <summary>It explodes. False if it already had.</summary>
        public bool Explode()
        {
            if (Wrecked)
            {
                return false;
            }

            Wrecked = true;
            Health = 0f;
            _burning = 0f;
            WreckedFor = 0f;
            return true;
        }

        /// <summary>As new.</summary>
        public void Repair()
        {
            Health = Full;
            _blowsSinceSmoke = 0;
            Wrecked = false;
            _burning = 0f;
            WreckedFor = 0f;
        }
    }
}
