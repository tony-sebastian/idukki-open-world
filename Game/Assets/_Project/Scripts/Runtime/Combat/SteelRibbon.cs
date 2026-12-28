using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Combat
{
    /// <summary>
    /// The blade of an urumi as what it is: a strip of spring steel 1.65 m long, 24 mm wide and 0.4 mm thick, held at one end. It cannot stretch; it bends easily over its flat
    /// side and hardly at all over its edge; it can twist along its length; the air holds its flat side back and lets its edge through; it lies on the ground and slides off
    /// bodies. Nothing steers it but the hand. Worked out in steps of about a millisecond, with the hand moved evenly between them, so it is the same at any frame rate.
    /// </summary>
    public sealed class SteelRibbon
    {
        public const int Nodes = 28; public const float Length = 1.65f, Width = 0.024f, Thickness = 0.0004f; const float Link = Length / (Nodes - 1), Density = 7850f, Stiffness = 2.0e11f;
        const float PerMetre = Density * Width * Thickness, NodeMass = PerMetre * Link, Bend = Stiffness * Width * Thickness * Thickness * Thickness / 12f;          // kg/m; N m2
        const float AirFlat = 0.5f * 1.2f * 1.3f * Width / PerMetre, AirEdge = 0.012f, StepSeconds = 0.0012f;

        /// <summary>The hand: where the blade leaves the grip, which way it points there, and which way its edge faces.</summary>
        public struct Grip { public Vector3 At, Way, Edge; public static Grip Between(Grip a, Grip b, float t) => new Grip { At = Vector3.Lerp(a.At, b.At, t), Way = Vector3.Slerp(a.Way, b.Way, t).normalized, Edge = Vector3.Slerp(a.Edge, b.Edge, t).normalized }; }
        /// <summary>A limb, a trunk, a man: a rounded post the blade cannot pass through. <see cref="Man"/> is the caller's number for somebody who can be cut, or -1.</summary>
        public struct Post { public Vector3 A, B, A0, B0; public float Radius; public int Man; }
        public struct Hit { public int Man, Node; public Vector3 At, Velocity; }

        public readonly Vector3[] At = new Vector3[Nodes], Edge = new Vector3[Nodes], Velocity = new Vector3[Nodes]; readonly Vector3[] _was = new Vector3[Nodes], _n = new Vector3[Nodes], _curve = new Vector3[Nodes]; readonly float[] _c = new float[Nodes], _d = new float[Nodes];
        /// <summary>The height of the ground under each node.</summary>
        public readonly float[] Ground = new float[Nodes];
        public readonly List<Post> Posts = new List<Post>(); public readonly List<Hit> Hits = new List<Hit>(); public float CutsFrom = 6.5f;
        Grip _last;

        public float TipSpeed => Velocity[Nodes - 1].magnitude;

        /// <summary>Hanging from the hand, at rest: let go straight out, away from bodies, and given time to come down.</summary>
        public void Begin(Grip hand)
        {
            _last = hand; Vector3 across = Vector3.ProjectOnPlane(hand.Edge, hand.Way).normalized; for (int i = 0; i < Nodes; i++) { At[i] = _was[i] = hand.At + hand.Way * (Link * i); Edge[i] = across; Velocity[i] = Vector3.zero; }
            const float h = 0.002f; for (int s = 0; s < 400; s++) { Step(hand, h, 1f); for (int i = 2; i < Nodes; i++) Velocity[i] *= 0.985f; }
        }

        /// <summary>Moves on by a frame. <paramref name="sampled"/> is called after every few steps with the time still to go, for whoever draws its path.</summary>
        public void Move(Grip hand, float seconds, System.Action<float> sampled = null)
        {
            Hits.Clear(); if (seconds <= 0f) return; if ((hand.At - _last.At).sqrMagnitude > 4f) { Vector3 jump = hand.At - _last.At; for (int i = 0; i < Nodes; i++) At[i] += jump; _last.At = hand.At; }        // he was put somewhere else
            int steps = Mathf.Clamp(Mathf.CeilToInt(seconds / StepSeconds), 1, 48); float h = seconds / steps; Grip from = _last; for (int s = 1; s <= steps; s++) { float t = s / (float)steps; Step(Grip.Between(from, hand, t), h, t); if (sampled != null && (s % 4 == 0 || s == steps)) sampled(seconds - s * h); }
            _last = hand;
        }

        void Step(Grip hand, float h, float t)
        {
            // Weight and air. The flat side meets 25 times the drag of the edge.
            for (int i = 2; i < Nodes; i++)
            {
                Vector3 v = Velocity[i] + Vector3.down * (9.81f * h), along = (At[Mathf.Min(i + 1, Nodes - 1)] - At[i - 1]).normalized, flat = Vector3.Cross(Edge[i], along); float square = Vector3.Dot(v, flat); v -= flat * (square * (1f - 1f / (1f + AirFlat * Mathf.Abs(square) * h))); v *= 1f / (1f + AirEdge * v.magnitude * h);
                _was[i] = At[i]; At[i] += v * h;
            }
            _was[0] = At[0]; _was[1] = At[1]; At[0] = hand.At; At[1] = hand.At + hand.Way * Link; Edge[0] = Edge[1] = Vector3.ProjectOnPlane(hand.Edge, hand.Way).normalized;

            // Spring: softly over the flat side, stiffly over the edge. There and back, so that neither end is favoured.
            float soft = 1f / (6f + Link * Link * Link / Bend * NodeMass / (h * h)), hard = 1f / (6f + Link * Link * Link / (Bend * 900f) * NodeMass / (h * h));
            for (int k = 0; k < 2 * (Nodes - 2); k++)
            {
                int i = k < Nodes - 2 ? k + 1 : 2 * (Nodes - 2) - k; Vector3 c = At[i - 1] - 2f * At[i] + At[i + 1], edge = Edge[i] * Vector3.Dot(c, Edge[i]), pull = (c - edge) * (soft * 0.5f) + edge * (hard * 0.5f);
                if (i - 1 > 1) At[i - 1] -= pull; if (i > 1) At[i] += 2f * pull; At[i + 1] -= pull;
            }
            Slide(h, t); for (int again = 0; again < 8 && KeepLength() > 0.0004f; again++) { }

            // It twists so as to bend over its flat side, and a twist spreads along it.
            for (int i = 2; i < Nodes; i++)
            {
                Vector3 along = (At[i] - At[i - 1]).normalized, e = Edge[i], bent = i < Nodes - 1 ? At[i - 1] - 2f * At[i] + At[i + 1] : Vector3.zero, over = Vector3.Cross(along, bent); float much = bent.magnitude / Link; if (Vector3.Dot(over, e) < 0f) over = -over;
                if (much > 1e-3f) e = Vector3.Lerp(e, over.normalized, Mathf.Min(0.5f, much * 60f * h)); Vector3 beside = Edge[i - 1] + (i < Nodes - 1 ? Edge[i + 1] : Edge[i - 1]); e = Vector3.Lerp(e, beside * 0.5f, Mathf.Min(0.45f, 160f * h)); e -= along * Vector3.Dot(e, along); Edge[i] = e.sqrMagnitude > 1e-6f ? e.normalized : Vector3.ProjectOnPlane(Edge[i - 1], along).normalized;
            }
            for (int i = 0; i < Nodes; i++) Velocity[i] = Vector3.ClampMagnitude((At[i] - _was[i]) / h, 60f);
            // Steel rings, but not for long: the shiver between neighbours dies away, the swing does not.
            for (int i = 1; i < Nodes - 1; i++) _curve[i] = Velocity[i - 1] - 2f * Velocity[i] + Velocity[i + 1]; float dull = Mathf.Min(0.2f, 45f * h); for (int i = 2; i < Nodes - 1; i++) Velocity[i] += _curve[i] * dull;
            for (int i = 2; i < Nodes; i++) if (At[i].y <= Ground[i] + 0.004f) { Vector3 v = Velocity[i]; if (v.y < 0f) v.y *= -0.15f; float level = new Vector2(v.x, v.z).magnitude, held = level > 1e-4f ? Mathf.Max(0f, level - 0.35f * 9.81f * h * 1.5f) / level : 0f; Velocity[i] = new Vector3(v.x * held, v.y, v.z * held); }
        }

        // Off the ground and off bodies. Somebody who can be cut is cut where it strikes him fast; otherwise it slides off him.
        void Slide(float h, float t)
        {
            for (int i = 2; i < Nodes; i++) if (At[i].y < Ground[i] + 0.003f) At[i].y = Ground[i] + 0.003f;
            for (int p = 0; p < Posts.Count; p++)
            {
                Post post = Posts[p]; Vector3 a = Vector3.Lerp(post.A0, post.A, t), b = Vector3.Lerp(post.B0, post.B, t), ab = b - a; float l = Mathf.Max(1e-6f, ab.sqrMagnitude);
                for (int i = 2; i < Nodes; i++)
                {
                    Vector3 off = At[i] - (a + ab * Mathf.Clamp01(Vector3.Dot(At[i] - a, ab) / l)); float d = off.magnitude; if (d >= post.Radius || d < 1e-5f) continue;
                    if (post.Man >= 0) { Vector3 v = (At[i] - _was[i]) / h; if (v.magnitude > CutsFrom) { if (!Hits.Exists(x => x.Man == post.Man)) Hits.Add(new Hit { Man = post.Man, Node = i, At = At[i], Velocity = v }); At[i] = Vector3.Lerp(At[i], _was[i], 0.05f); continue; } }       // through him, a little slower
                    At[i] += off * (post.Radius / d - 1f);
                }
            }
        }

        // Every link back to its length at once: a chain of rods is a band matrix with one row a link, solved from end to end. No rubber, however fast it is swung.
        float KeepLength()
        {
            const int First = 1, Last = Nodes - 2;          // link k joins node k and k + 1; nodes 0 and 1 are the hand's
            float worst = 0f; for (int k = First; k <= Last; k++) { Vector3 d = At[k + 1] - At[k]; float l = d.magnitude; _n[k] = l > 1e-6f ? d / l : Vector3.down; worst = Mathf.Max(worst, Mathf.Abs(l - Link)); } if (worst < 0.0002f) return worst;
            for (int k = First; k <= Last; k++)
            {
                float free = k > 1 ? 1f : 0f, over = Vector3.Dot(At[k + 1] - At[k], _n[k]) - Link, main = free + 1f, before = k > First ? -free * Vector3.Dot(_n[k - 1], _n[k]) : 0f, after = k < Last ? -Vector3.Dot(_n[k], _n[k + 1]) : 0f, m = main - before * (k > First ? _c[k - 1] : 0f);
                _c[k] = after / m; _d[k] = (over - before * (k > First ? _d[k - 1] : 0f)) / m;
            }
            for (int k = Last - 1; k >= First; k--) _d[k] -= _c[k] * _d[k + 1];
            for (int k = First; k <= Last; k++) { Vector3 move = _n[k] * _d[k]; if (k > 1) At[k] += move; At[k + 1] -= move; }
            return worst;
        }

        /// <summary>It has struck something hard: the part from this node on is stopped there and springs back.</summary>
        public void Strike(int node, Vector3 at, Vector3 normal) { At[node] = at; float into = Vector3.Dot(Velocity[node], normal); if (into < 0f) Velocity[node] -= normal * (into * 1.35f); Velocity[node] *= 0.7f; }
    }
}
