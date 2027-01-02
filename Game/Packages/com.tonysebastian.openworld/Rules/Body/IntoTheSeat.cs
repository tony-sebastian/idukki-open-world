using System;
using System.Numerics;

namespace OpenWorld.Rules.Body
{
    /// <summary>
    /// He climbs in from where he stands, over the sill and into the seat, and out the same way: the body takes a moment for what the
    /// controls do at once. Places are in the vehicle's own space, x across it and z along it.
    /// </summary>
    public sealed class IntoTheSeat
    {
        const float InTakes = 0.8f;
        const float OutTakes = 0.6f;
        const float Near = 4.5f;

        float _done = 1f;
        Vector3 _from;

        /// <summary>He is on his way in or out.</summary>
        public bool UnderWay => _done < 1f;

        /// <summary>How far he is, 0 to 1, slowly at both ends.</summary>
        public float Share => Maths.SmoothStep(0f, 1f, _done);

        /// <summary>His hands are free to take the wheel.</summary>
        public bool HandsAreThere => _done > 0.7f;

        /// <summary>How much of the seated pose his hands and feet have already: they come to it at the end.</summary>
        public float Settled => Maths.InverseLerp(0.55f, 1f, _done);

        /// <summary>
        /// Whether it is to be seen at all: not from far away (he was put there), nor into a vehicle that lies on its side, nor before
        /// the game has begun.
        /// </summary>
        public static bool IsSeen(float metresAway, float upright, float gameSeconds) =>
            metresAway < Near && upright > 0.6f && gameSeconds > 1f;

        public void Begin(Vector3 from)
        {
            _from = from;
            _done = 0f;
        }

        public void Stop() => _done = 1f;

        /// <summary>Where he is now, on his way to <paramref name="to"/>.</summary>
        public Vector3 Step(Vector3 to, bool goesIn, float seconds)
        {
            _done = Math.Min(1f, _done + seconds / (goesIn ? InTakes : OutTakes));
            Vector3 inside = goesIn ? to : _from;
            float outside = goesIn ? _from.X : to.X;
            float side = outside < 0f ? -1f : 1f;
            var sill = new Vector3(side * Math.Max(0.75f, Math.Abs(inside.X) + 0.35f), inside.Y + 0.32f, inside.Z + 0.05f);
            float t = Share;
            float left = 1f - t;
            return left * left * _from + 2f * left * t * sill + t * t * to;
        }
    }
}
