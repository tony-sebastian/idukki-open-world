using UnityEngine;

namespace Idukki.Combat
{
    /// <summary>
    /// How the swordsman moves an urumi: the way of the hand, of the grip in it and of the trunk, for each stroke and for the whirl. A flexible blade is never chopped with; it is
    /// kept going in circles, and every stroke grows out of the circle before it. Places are metres from the right shoulder: x to his right, y up, z ahead.
    /// </summary>
    public static class UrumiForm
    {
        public struct Pose { public Vector3 Hand, Way; public float Twist, Turn, Lift; public static Pose Blend(Pose a, Pose b, float t) => new Pose { Hand = Vector3.Lerp(a.Hand, b.Hand, t), Way = Vector3.Slerp(a.Way, b.Way, t), Twist = Mathf.Lerp(a.Twist, b.Twist, t), Turn = b.Turn, Lift = Mathf.Lerp(a.Lift, b.Lift, t) }; }
        readonly struct Key { public readonly float T, Twist; public readonly Vector3 Hand, Way; public Key(float t, float x, float y, float z, float wx, float wy, float wz, float twist) { T = t; Hand = new Vector3(x, y, z); Way = new Vector3(wx, wy, wz).normalized; Twist = twist; } }

        // Up from the hip in a circle behind the right shoulder, then across at the height of the chest and on past the left shoulder.
        static readonly Key[] Across =
        {
            new Key(0.00f,  0.14f, -0.42f,  0.18f,  0.15f, -0.75f,  0.60f,   5f), new Key(0.10f,  0.30f, -0.34f, -0.16f,  0.35f, -0.55f, -0.75f,  20f), new Key(0.20f,  0.36f,  0.10f, -0.24f,  0.45f,  0.45f, -0.80f,  38f),
            new Key(0.29f,  0.46f,  0.16f,  0.00f,  0.95f,  0.28f, -0.25f,  28f), new Key(0.37f,  0.34f,  0.04f,  0.38f,  0.70f,  0.04f,  0.72f,   4f), new Key(0.45f,  0.02f, -0.02f,  0.52f, -0.10f, -0.02f,  1.00f, -18f),
            new Key(0.53f, -0.28f, -0.02f,  0.40f, -0.85f,  0.00f,  0.52f, -36f), new Key(0.62f, -0.38f,  0.02f,  0.22f, -0.95f,  0.08f, -0.30f, -44f), new Key(0.74f, -0.36f,  0.08f,  0.16f, -0.55f,  0.25f, -0.80f, -44f),
        };
        // Over the left shoulder and back the other way, the arm opening to the right.
        static readonly Key[] Back =
        {
            new Key(0.00f, -0.36f,  0.08f,  0.16f, -0.55f,  0.25f, -0.80f, -44f), new Key(0.09f, -0.30f,  0.20f,  0.16f, -0.60f,  0.55f, -0.55f, -46f), new Key(0.18f, -0.32f,  0.14f,  0.30f, -0.95f,  0.25f,  0.10f, -38f),
            new Key(0.26f, -0.12f,  0.04f,  0.48f, -0.55f,  0.03f,  0.84f, -16f), new Key(0.34f,  0.20f,  0.00f,  0.50f,  0.35f, -0.02f,  0.94f,   8f), new Key(0.42f,  0.46f, -0.02f,  0.28f,  0.98f,  0.00f,  0.20f,  26f),
            new Key(0.52f,  0.50f,  0.02f,  0.00f,  0.75f,  0.06f, -0.66f,  38f), new Key(0.64f,  0.40f,  0.12f, -0.16f,  0.25f,  0.25f, -0.94f,  40f),
        };
        // Once round over the head, and out at the height of a man's neck while he leaps round after it.
        static readonly Key[] Round =
        {
            new Key(0.00f,  0.40f,  0.12f, -0.16f,  0.25f,  0.25f, -0.94f,  40f), new Key(0.09f,  0.18f,  0.42f, -0.08f, -0.55f,  0.30f, -0.80f,  25f), new Key(0.17f, -0.06f,  0.48f,  0.04f, -0.98f,  0.20f,  0.10f,   5f),
            new Key(0.25f, -0.02f,  0.44f,  0.22f, -0.15f,  0.14f,  0.98f,   0f), new Key(0.33f,  0.28f,  0.30f,  0.34f,  0.80f,  0.08f,  0.60f,  10f), new Key(0.42f,  0.50f,  0.16f,  0.14f,  0.97f,  0.02f,  0.22f,  18f),
            new Key(0.60f,  0.53f,  0.10f,  0.10f,  0.96f,  0.00f,  0.28f,  18f), new Key(0.84f,  0.52f,  0.06f,  0.12f,  0.92f, -0.04f,  0.38f,  14f), new Key(1.00f,  0.40f, -0.18f,  0.26f,  0.60f, -0.45f,  0.66f,   6f),
        };
        static readonly Key[][] All = { Across, Back, Round }; public static readonly float[] Lasts = { 0.74f, 0.64f, 1.02f };
        const float TurnFrom = 0.30f, TurnTo = 0.86f;

        public static Pose Stroke(int which, float t)
        {
            Key[] k = All[which]; int i = 0; while (i < k.Length - 2 && t > k[i + 1].T) i++; Key a = k[Mathf.Max(0, i - 1)], b = k[i], c = k[i + 1], d = k[Mathf.Min(k.Length - 1, i + 2)]; float u = Mathf.Clamp01(Mathf.InverseLerp(b.T, c.T, t));
            var p = new Pose { Hand = Curve(a.Hand, b.Hand, c.Hand, d.Hand, u), Way = Curve(a.Way, b.Way, c.Way, d.Way, u).normalized, Twist = Mathf.Lerp(b.Twist, c.Twist, Mathf.SmoothStep(0f, 1f, u)) };
            if (which == 2) { float r = Mathf.Clamp01(Mathf.InverseLerp(TurnFrom, TurnTo, t)); p.Turn = 360f * Mathf.SmoothStep(0f, 1f, r); p.Lift = 0.20f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(Mathf.InverseLerp(0.36f, 0.78f, t))); }
            return p;
        }

        /// <summary>
        /// The whirl: a wheel on his right, a wheel on his left, and over again, always turning the same way, because a flexible blade whose turning is reversed falls together.
        /// The numbers were found by trying some hundreds and keeping what holds the blade open and off his body (UrumiPreview.Search): how far the wheels lean outwards, where
        /// their middles are, how big a circle the hand makes, how far it goes ahead of the blade, which way round.
        /// </summary>
        public struct Wheels { public float Lean, Right, Left, High, Ahead, Radius, Lead, Way, Rate; }
        public static Wheels Best = new Wheels { Lean = 0.57f, Right = 0.31f, Left = -0.20f, High = 0.16f, Ahead = 0.09f, Radius = 0.30f, Lead = 1.77f, Way = -1f, Rate = 1.58f };

        /// <param name="turns">Turns made so far: one on the right, one on the left.</param>
        public static Pose Whirl(float turns) => Whirl(turns, Best);
        public static Pose Whirl(float turns, Wheels w)
        {
            float a = turns * Mathf.PI * 2f, side = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.7f, 0.7f, Mathf.Cos(a * 0.5f + Mathf.PI * 0.25f))), lean = Mathf.Lerp(w.Lean, -w.Lean, side), lead = a + w.Lead; var up = new Vector3(Mathf.Sin(lean), Mathf.Cos(lean), 0f);
            Vector3 On(float x) => up * Mathf.Cos(x) + Vector3.forward * (w.Way * Mathf.Sin(x)); return new Pose { Hand = new Vector3(Mathf.Lerp(w.Left, w.Right, side), w.High, w.Ahead) + On(lead) * w.Radius, Way = On(a), Twist = Mathf.Lerp(-26f, 22f, side) };
        }

        static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) => b + 0.5f * t * (c - a + t * (2f * a - 5f * b + 4f * c - d + t * (3f * (b - c) + d - a)));
    }
}
