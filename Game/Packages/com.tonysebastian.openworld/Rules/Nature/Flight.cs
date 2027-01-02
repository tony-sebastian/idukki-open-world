using System;
using System.Collections.Generic;
using System.Numerics;

namespace OpenWorld.Rules.Nature
{
    /// <summary>
    /// How birds cross the sky in small parties at tree-top height, each kind at its own speed and wing-beat: from the edge of sight,
    /// over the watcher and out the other side, in a loose, ragged V behind the first.
    /// </summary>
    public static class Flight
    {
        const float ClimbsASecond = 3.2f;
        const float WingsAtRest = 6f;
        const float LeastHigh = 6f;

        /// <summary>One of several by how common each is; -1 when none is there at all. <paramref name="dice"/> lies between 0 and 1.</summary>
        public static int Pick(IReadOnlyList<float> commonness, float dice)
        {
            float total = 0f;
            foreach (float one in commonness)
            {
                total += one;
            }

            float roll = dice * total;
            int last = -1;
            for (int i = 0; i < commonness.Count; i++)
            {
                if (commonness[i] <= 0f)
                {
                    continue;
                }

                last = i;
                roll -= commonness[i];
                if (roll <= 0f)
                {
                    return i;
                }
            }

            return last;
        }

        /// <summary>How many there are in a party.</summary>
        public static int PartyOf(int least, int most, float dice) => least + (int)(dice * (most - least + 0.999f));

        /// <summary>
        /// How much of its climb a party has behind it a moment later: 0 as it leaves the ground, 1 at its <paramref name="height"/>.
        /// </summary>
        public static float Risen(float rise, float height, float seconds) =>
            Maths.Towards(rise, 1f, seconds * ClimbsASecond / Math.Max(3f, height));

        /// <summary>The share of its speed a party has while it climbs.</summary>
        public static float Pace(float rise) => Maths.Lerp(0.45f, 1f, rise);

        /// <summary>Each strays a little from its place, in its own time.</summary>
        public static Vector3 Strays(float now, float seed)
        {
            return new Vector3(MathF.Sin(now * 0.6f + seed), MathF.Sin(now * 0.9f + seed * 2f) * 0.6f, MathF.Cos(now * 0.5f + seed * 3f))
                * 0.8f;
        }

        /// <summary>
        /// The height one of a party flies at: with the party, and never into a hill under it. <paramref name="ground"/> is the ground
        /// under the bird, <paramref name="partyGround"/> that under the party's middle, <paramref name="offset"/> its own place above it.
        /// </summary>
        public static float Height(float ground, float partyGround, float partyHeight, float offset, float rise)
        {
            float clear = ground + Math.Min(LeastHigh, partyHeight) * rise;
            return Math.Max(clear, partyGround + (partyHeight + offset) * rise + 0.1f);
        }

        /// <summary>Bursts of wing-beats with glides between. <paramref name="noise"/> wanders between 0 and 1, for each bird in its own time.</summary>
        public static bool Beats(bool climbs, float glides, float noise) => climbs || glides <= 0f || noise > glides;

        /// <summary>How far up its wings are, in degrees.</summary>
        public static float Wings(bool beats, bool climbs, float now, float beatsPerSecond, float phase, float degrees)
        {
            if (!beats)
            {
                return WingsAtRest;
            }

            float beat = now * beatsPerSecond * (climbs ? 1.4f : 1f) + phase;
            return MathF.Sin(beat * MathF.PI * 2f) * degrees;
        }

        /// <summary>The place of the so-manieth behind the first: to its right, up, and forward.</summary>
        public static Vector3 PlaceInTheParty(int nth, float diceAside, float diceUp, float diceBehind)
        {
            if (nth == 0)
            {
                return Vector3.Zero;
            }

            float side = nth % 2 == 0 ? 1f : -1f;
            return new Vector3(side * (1.2f + nth * 0.9f) * (0.7f + diceAside * 0.6f), (diceUp - 0.5f) * 2f, -nth * (1f + diceBehind));
        }
    }

    /// <summary>Kites and eagles circle high over the watcher on still wings.</summary>
    public sealed class Soaring
    {
        const float Follows = 3f;
        const float LeftBehind = 60f;

        readonly float _radius;
        readonly float _height;
        readonly float _seed;
        float _angle;

        /// <param name="angle">Where on its circle it begins, in radians.</param>
        /// <param name="turn">1 or -1: which way round.</param>
        public Soaring(float angle, float radius, float height, float turn, float seed)
        {
            _angle = angle;
            _radius = radius;
            _height = height;
            Turn = turn;
            _seed = seed;
        }

        public float Turn { get; }

        /// <summary>From the middle of the circle to where it is, on the level.</summary>
        public Vector3 Out => new Vector3(MathF.Cos(_angle), 0f, MathF.Sin(_angle)) * _radius;

        /// <summary>The way it flies.</summary>
        public Vector3 Way => new Vector3(-MathF.Sin(_angle), 0f, MathF.Cos(_angle)) * Turn;

        /// <summary>The circle drifts so as to stay over whoever is watching: how far its middle goes, for one so far off.</summary>
        public static float Drifts(float metresOff, float seconds) => metresOff > LeftBehind ? Follows * seconds : 0f;

        public void Step(float speed, float seconds) => _angle += Turn * speed / _radius * seconds;

        /// <summary>How high it is over the ground, rising and sinking slowly.</summary>
        public float High(float now) => _height + MathF.Sin(now * 0.11f + _seed) * 6f;

        /// <summary>Its wings, held in a shallow V, in degrees.</summary>
        public float Wings(float now) => 9f + MathF.Sin(now * 0.7f + _seed) * 3f;
    }
}
