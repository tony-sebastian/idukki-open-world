using System;
using System.Collections.Generic;
using System.Numerics;

namespace OpenWorld.Rules.Combat
{
    /// <summary>
    /// The blade of an urumi as what it is: a strip of spring steel 1.65 m long, 24 mm wide and 0.4 mm thick, held at one end. It cannot
    /// stretch; it bends easily over its flat side and hardly at all over its edge; it can twist along its length; the air holds its flat
    /// side back and lets its edge through; it lies on the ground and slides off bodies. Nothing steers it but the hand. Worked out in
    /// steps of about a millisecond, with the hand moved evenly between them, so it is the same at any frame rate.
    /// </summary>
    public sealed class SteelRibbon
    {
        public const int Nodes = 28;
        public const float Length = 1.65f;
        public const float Width = 0.024f;
        public const float Thickness = 0.0004f;

        /// <summary>Slower than this, in metres a second, it slides off him.</summary>
        public const float CutsFrom = 6.5f;

        const int FirstThrown = 6;
        const float Link = Length / (Nodes - 1);
        const float Density = 7850f;
        const float Stiffness = 2.0e11f;
        const float PerMetre = Density * Width * Thickness;
        const float NodeMass = PerMetre * Link;
        const float Bend = Stiffness * Width * Thickness * Thickness * Thickness / 12f;
        const float AirFlat = 0.5f * 1.2f * 1.3f * Width / PerMetre;
        const float AirEdge = 0.012f;
        const float Gravity = 9.81f;
        const float StepSeconds = 0.0012f;
        const float Fastest = 60f;
        const int MostSteps = 48;

        readonly Vector3[] _was = new Vector3[Nodes];
        readonly Vector3[] _shiver = new Vector3[Nodes];
        readonly LinkedRods _rods = new LinkedRods(Nodes, Link);
        BladeGrip _last;

        public Vector3[] At { get; } = new Vector3[Nodes];

        public Vector3[] Edge { get; } = new Vector3[Nodes];

        public Vector3[] Velocity { get; } = new Vector3[Nodes];

        /// <summary>The height of the ground under each node.</summary>
        public float[] Ground { get; } = new float[Nodes];

        public List<BladePost> Posts { get; } = new List<BladePost>();

        public List<BladeHit> Hits { get; } = new List<BladeHit>();

        public float TipSpeed => Velocity[Nodes - 1].Length();

        /// <summary>Thrown outwards from a place, the end more than the beginning, by so many metres a second.</summary>
        public void ThrowOut(Vector3 from, float much)
        {
            if (much <= 0f)
            {
                return;
            }

            for (int i = FirstThrown; i < Nodes; i++)
            {
                Vector3 away = At[i] - from;
                away.Y = 0f;
                if (away.LengthSquared() > 1e-10f)
                {
                    Velocity[i] += Vector3.Normalize(away) * (much * i / Nodes);
                }
            }
        }

        /// <summary>Hanging from the hand, at rest: let go straight out, away from bodies, and given time to come down.</summary>
        public void Begin(BladeGrip hand)
        {
            _last = hand;
            Vector3 across = hand.Edge.Across(hand.Way).Unit();
            for (int i = 0; i < Nodes; i++)
            {
                At[i] = hand.At + hand.Way * (Link * i);
                _was[i] = At[i];
                Edge[i] = across;
                Velocity[i] = Vector3.Zero;
            }

            for (int s = 0; s < 400; s++)
            {
                Step(hand, 0.002f, 1f);
                for (int i = 2; i < Nodes; i++)
                {
                    Velocity[i] *= 0.985f;
                }
            }
        }

        /// <summary>
        /// Moves on by a frame. <paramref name="sampled"/> is called after every few steps with the time still to go, for whoever draws
        /// its path.
        /// </summary>
        public void Move(BladeGrip hand, float seconds, Action<float> sampled = null)
        {
            Hits.Clear();
            if (seconds <= 0f)
            {
                return;
            }

            GoAlong(hand.At);
            int steps = Math.Clamp((int)MathF.Ceiling(seconds / StepSeconds), 1, MostSteps);
            float h = seconds / steps;
            BladeGrip from = _last;
            for (int s = 1; s <= steps; s++)
            {
                float share = s / (float)steps;
                Step(BladeGrip.Between(from, hand, share), h, share);
                if (s % 4 == 0 || s == steps)
                {
                    sampled?.Invoke(seconds - s * h);
                }
            }

            _last = hand;
        }

        /// <summary>It has struck something hard: the part from this node on is stopped there and springs back.</summary>
        public void Strike(int node, Vector3 at, Vector3 normal)
        {
            At[node] = at;
            float into = Vector3.Dot(Velocity[node], normal);
            if (into < 0f)
            {
                Velocity[node] -= normal * (into * 1.35f);
            }

            Velocity[node] *= 0.7f;
        }

        // He was put somewhere else, and the blade with him.
        void GoAlong(Vector3 hand)
        {
            Vector3 jump = hand - _last.At;
            if (jump.LengthSquared() <= 4f)
            {
                return;
            }

            for (int i = 0; i < Nodes; i++)
            {
                At[i] += jump;
            }

            _last.At = hand;
        }

        void Step(BladeGrip hand, float h, float share)
        {
            for (int i = 2; i < Nodes; i++)
            {
                Fall(i, h);
            }

            Hold(hand);
            Spring(h);
            StayOutOfTheGround();
            foreach (BladePost post in Posts)
            {
                SlideOff(post, h, share);
            }

            _rods.KeepLength(At);
            for (int i = 2; i < Nodes; i++)
            {
                Twist(i, h);
            }

            for (int i = 0; i < Nodes; i++)
            {
                Velocity[i] = ((At[i] - _was[i]) / h).AtMost(Fastest);
            }

            StopShivering(h);
            for (int i = 2; i < Nodes; i++)
            {
                Drag(i, h);
            }
        }

        // Weight and air. The flat side meets 25 times the drag of the edge.
        void Fall(int i, float h)
        {
            Vector3 v = Velocity[i] - Vector3.UnitY * (Gravity * h);
            Vector3 along = (At[Math.Min(i + 1, Nodes - 1)] - At[i - 1]).Unit();
            Vector3 flat = Vector3.Cross(Edge[i], along);
            float square = Vector3.Dot(v, flat);
            v -= flat * (square * (1f - 1f / (1f + AirFlat * MathF.Abs(square) * h)));
            v *= 1f / (1f + AirEdge * v.Length() * h);
            _was[i] = At[i];
            At[i] += v * h;
        }

        // The first two nodes are the hand's.
        void Hold(BladeGrip hand)
        {
            _was[0] = At[0];
            _was[1] = At[1];
            At[0] = hand.At;
            At[1] = hand.At + hand.Way * Link;
            Edge[0] = hand.Edge.Across(hand.Way).Unit();
            Edge[1] = Edge[0];
        }

        // Softly over the flat side, stiffly over the edge. There and back, so that neither end is favoured.
        void Spring(float h)
        {
            float soft = 1f / (6f + Link * Link * Link / Bend * NodeMass / (h * h));
            float hard = 1f / (6f + Link * Link * Link / (Bend * 900f) * NodeMass / (h * h));
            for (int i = 1; i < Nodes - 1; i++)
            {
                Straighten(i, soft, hard);
            }

            for (int i = Nodes - 2; i > 0; i--)
            {
                Straighten(i, soft, hard);
            }
        }

        void Straighten(int i, float soft, float hard)
        {
            Vector3 bent = At[i - 1] - 2f * At[i] + At[i + 1];
            Vector3 overTheEdge = Edge[i] * Vector3.Dot(bent, Edge[i]);
            Vector3 pull = (bent - overTheEdge) * (soft * 0.5f) + overTheEdge * (hard * 0.5f);
            if (i > 2)
            {
                At[i - 1] -= pull;
            }

            if (i > 1)
            {
                At[i] += 2f * pull;
            }

            At[i + 1] -= pull;
        }

        void StayOutOfTheGround()
        {
            for (int i = 2; i < Nodes; i++)
            {
                At[i].Y = MathF.Max(At[i].Y, Ground[i] + 0.003f);
            }
        }

        // Somebody who can be cut is cut where it strikes him fast; otherwise it slides off him.
        void SlideOff(BladePost post, float h, float share)
        {
            Vector3 a = Directions.Between(post.A0, post.A, share);
            Vector3 ab = Directions.Between(post.B0, post.B, share) - a;
            float square = MathF.Max(1e-6f, ab.LengthSquared());
            for (int i = 2; i < Nodes; i++)
            {
                float along = Maths.Clamp(Vector3.Dot(At[i] - a, ab) / square, 0f, 1f);
                Vector3 off = At[i] - (a + ab * along);
                float away = off.Length();
                if (away >= post.Radius || away < 1e-5f || Cuts(post, i, h))
                {
                    continue;
                }

                At[i] += off * (post.Radius / away - 1f);
            }
        }

        // Through him, a little slower.
        bool Cuts(in BladePost post, int i, float h)
        {
            if (post.Man < 0)
            {
                return false;
            }

            Vector3 v = (At[i] - _was[i]) / h;
            if (v.Length() <= CutsFrom)
            {
                return false;
            }

            if (!IsHit(post.Man))
            {
                Hits.Add(
                    new BladeHit
                    {
                        Man = post.Man,
                        Part = post.Part,
                        Node = i,
                        At = At[i],
                        Velocity = v,
                    }
                );
            }

            At[i] = Directions.Between(At[i], _was[i], 0.05f);
            return true;
        }

        bool IsHit(int man)
        {
            foreach (BladeHit hit in Hits)
            {
                if (hit.Man == man)
                {
                    return true;
                }
            }

            return false;
        }

        // It twists so as to bend over its flat side, and a twist spreads along it.
        void Twist(int i, float h)
        {
            bool tip = i == Nodes - 1;
            Vector3 along = (At[i] - At[i - 1]).Unit();
            Vector3 bent = tip ? Vector3.Zero : At[i - 1] - 2f * At[i] + At[i + 1];
            Vector3 over = Vector3.Cross(along, bent);
            Vector3 edge = Edge[i];
            float much = bent.Length() / Link;
            if (Vector3.Dot(over, edge) < 0f)
            {
                over = -over;
            }

            if (much > 1e-3f)
            {
                edge = Directions.Between(edge, over.Unit(), MathF.Min(0.5f, much * 60f * h));
            }

            Vector3 beside = (Edge[i - 1] + (tip ? Edge[i - 1] : Edge[i + 1])) * 0.5f;
            edge = Directions.Between(edge, beside, MathF.Min(0.45f, 160f * h));
            edge -= along * Vector3.Dot(edge, along);
            Edge[i] = edge.LengthSquared() > 1e-6f ? edge.Unit() : Edge[i - 1].Across(along).Unit();
        }

        // Steel rings, but not for long: the shiver between neighbours dies away, the swing does not.
        void StopShivering(float h)
        {
            float dull = MathF.Min(0.2f, 45f * h);
            for (int i = 1; i < Nodes - 1; i++)
            {
                _shiver[i] = Velocity[i - 1] - 2f * Velocity[i] + Velocity[i + 1];
            }

            for (int i = 2; i < Nodes - 1; i++)
            {
                Velocity[i] += _shiver[i] * dull;
            }
        }

        // On the ground it is held back, and it does not bounce much.
        void Drag(int i, float h)
        {
            if (At[i].Y > Ground[i] + 0.004f)
            {
                return;
            }

            Vector3 v = Velocity[i];
            float level = new Vector2(v.X, v.Z).Length();
            float held = level > 1e-4f ? MathF.Max(0f, level - 0.35f * Gravity * h * 1.5f) / level : 0f;
            Velocity[i] = new Vector3(v.X * held, v.Y < 0f ? v.Y * -0.15f : v.Y, v.Z * held);
        }
    }
}
