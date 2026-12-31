using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Lays every junction as a road gang does: one sheet of tar over all the roads that meet, its corners rounded, its height flowing from each road
    /// into the next without a crease. Each road is cut back to where it runs clear of the others; inside, the outline is the union of the roads with every
    /// inner corner filled to a radius (a morphological closing), and the height at a point is a blend of the roads near it, the bigger road counting most.
    /// The sheet meets each road's own strip exactly on the strip's end edge: same corners, same height, same slope.
    /// </summary>
    public static partial class JunctionBuilder
    {
        const float Cell = 0.8f; // metres between two points of the sheet
        const int Rolls = 260; // passes of the roller over the finished heights
        const float Blend = 7f; // how far beyond its edge a road still pulls the height towards its own
        const float EndZone = 6f; // over this stretch before a cut the sheet becomes exactly the road that leaves there
        const int Longest = 30; // samples (60 m): roads that still overlap there run side by side, which ConformOverlaps looks after
        const float Close = 16f; // metres: junctions nearer than this along a road are one junction
        const float Island = 40f; // square metres: less earth than this between lanes is tarred over
        const float Bare = 0.8f; // tar spills this far onto an earth track

        /// <summary>Set IDUKKI_TRACE to a road's number on the map to have the roads of its junctions written to the log.</summary>
        static readonly string Trace = System.Environment.GetEnvironmentVariable("IDUKKI_TRACE");

        sealed class Arm
        {
            public int Junction { get; set; }
            public int Run { get; set; }
            public int Node { get; set; }
            public int Step { get; set; }
            public int Most { get; set; }
            public int Cut { get; set; }
            public int FarJunction { get; set; } = -1;
            public bool Shared { get; set; }
            public bool Inner { get; set; }
            public float Half { get; set; }
            public float Metres { get; set; }
        }

        // One road as the sheet sees it: its course from the node outwards, a little past the cut.
        sealed class Leg
        {
            public Vector2[] P { get; set; }
            public float[] H { get; set; }
            public bool[] Wet { get; set; }
            public float Half { get; set; }
            public float Weight { get; set; }
            public bool Out { get; set; }
            public bool Paved { get; set; }
            public int Run { get; set; }
            public int CutAt { get; set; }
            public Vector2 Cut { get; set; }
            public Vector2 Along { get; set; }
            public float CutH { get; set; }
            public Vector3 Normal { get; set; }
            public Vector2 Min { get; set; }
            public Vector2 Max { get; set; }

            public void Nearest(Vector2 p, out float dist, out float h, out int seg, out float t)
            {
                float best = float.MaxValue;
                seg = 0;
                t = 0f;
                for (int i = 0; i + 1 < P.Length; i++)
                {
                    Vector2 ab = P[i + 1] - P[i];
                    float l = ab.sqrMagnitude;
                    float u = l < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - P[i], ab) / l);
                    float d = (P[i] + ab * u - p).sqrMagnitude;
                    if (d < best)
                    {
                        best = d;
                        seg = i;
                        t = u;
                    }
                }
                dist = Mathf.Sqrt(best);
                h = Mathf.Lerp(H[seg], H[seg + 1], t);
            }

            /// <summary>Past the cut, measured along the road; far negative away from the cut's own end of the road.</summary>
            public float Past(Vector2 p) => Out ? Vector2.Dot(p - Cut, Along) : float.MinValue;
        }

        static float DistanceToPath(Vector2 p, Run r, int from, int step, int count)
        {
            float best = (r.P[from] - p).sqrMagnitude;
            for (int k = 0; k < count; k++)
            {
                Vector2 a = r.P[from + step * k];
                Vector2 ab = r.P[from + step * (k + 1)] - a;
                float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, (a + ab * t - p).sqrMagnitude);
            }
            return Mathf.Sqrt(best);
        }

        static float Radius(float narrow, float wide) => Mathf.Clamp(0.22f * (narrow + wide) + 1f, 2f, 4.5f);

        /// <summary>
        /// Builds all junctions of a window. Junctions a few metres apart on one road are built as one. <paramref name="taken"/> marks the samples of each road
        /// that now lie inside a junction and get no strip of their own (<see cref="RoadNetwork.Spans"/>). A junction with fewer than two roads leaving it here
        /// (at the window's edge) gets none.
        /// </summary>
        public static List<JunctionPatch> Build(List<Run> runs, List<Junction> junctions, bool[][] overWater, out bool[][] taken)
        {
            var work = new JunctionPlan(runs, junctions, overWater);
            List<JunctionPatch> made = work.Run();
            taken = work.Taken;
            return made;
        }

        // The same road, or another that goes on from it in a straight line and in the same width: no corner between them to round.
        static bool Continues(List<Run> runs, Arm a, Arm b)
        {
            if (a.Run == b.Run && a.Node == b.Node)
            {
                return true;
            }

            if (a.Junction != b.Junction)
            {
                return a.Run == b.Run && !b.Inner;
            }

            Vector2 Way(Arm x)
            {
                Run r = runs[x.Run];
                return (r.P[x.Node + x.Step * Mathf.Min(3, x.Most)] - r.P[x.Node]).normalized;
            }
            return Vector2.Dot(Way(a), Way(b)) < -0.94f;
        }

        static Leg MakeLeg(List<Run> runs, Arm a, bool[][] overWater)
        {
            Run r = runs[a.Run];
            int count = a.Inner ? a.Most : a.Cut;
            while (!a.Inner && count < a.Cut + 2 && a.Node + a.Step * (count + 1) >= 0 && a.Node + a.Step * (count + 1) < r.Count)
            {
                count++;
            }

            var leg = new Leg
            {
                P = new Vector2[count + 1],
                H = new float[count + 1],
                Wet = new bool[count + 1],
                Half = a.Half,
                Out = !a.Inner,
                Run = a.Run,
                CutAt = a.Cut,
                Paved = WorldBuild.Paved(r),
                Min = Vector2.one * float.MaxValue,
                Max = Vector2.one * float.MinValue,
            };
            bool wet = false;
            for (int k = 0; k <= count; k++)
            {
                int s = a.Node + a.Step * k;
                leg.P[k] = r.P[s];
                leg.H[k] = r.H[s];
                leg.Wet[k] = overWater[a.Run][s];
                wet |= leg.Wet[k];
                if (k <= a.Cut)
                {
                    leg.Min = Vector2.Min(leg.Min, r.P[s]);
                    leg.Max = Vector2.Max(leg.Max, r.P[s]);
                }
            }
            bool through = a.Node > 0 && a.Node < r.Count - 1;
            leg.Weight =
                a.Half
                * a.Half
                * (
                    r.Way.cls switch
                    {
                        "primary" or "secondary" or "trunk" => 4f,
                        "tertiary" => 2.5f,
                        "track" => 0.5f,
                        _ => 1f,
                    }
                )
                * (through ? 2f : 1f)
                * (wet ? 8f : 1f);
            if (!leg.Out)
            {
                return leg;
            }
            // The end edge exactly as the strip that begins there has it (RoadNetwork.Ribbon): square to its first piece, or, where two junctions share it, to
            // both.
            EndEdge(a, r, leg);
            return leg;
        }

        static void EndEdge(Arm a, Run r, Leg leg)
        {
            int c = a.Node + a.Step * a.Cut,
                before = Mathf.Clamp(
                    a.Shared ? c - 1
                        : a.Step == 1 ? c
                        : c - 1,
                    0,
                    r.Count - 1
                ),
                after = Mathf.Clamp(
                    a.Shared ? c + 1
                        : a.Step == 1 ? c + 1
                        : c,
                    0,
                    r.Count - 1
                );
            if (before == after)
            {
                if (a.Step == 1)
                {
                    before = c - 1;
                }
                else
                {
                    after = c + 1;
                }
            }
            Vector2 d = r.P[after] - r.P[before];
            float run = Mathf.Max(0.01f, d.magnitude);
            float slope = (r.H[after] - r.H[before]) / run;
            d /= run;
            leg.Normal = new Vector3(-d.x * slope, 1f, -d.y * slope).normalized;
            leg.Cut = r.P[c];
            leg.CutH = r.H[c];
            leg.Along = d * a.Step;
        }

        static float Smooth01(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        static System.Action Sheet(JunctionPatch patch, List<Leg> legs, float radius) => new SheetOfTar(patch, legs, radius).Run();
    }

    /// <summary>The height of a junction's sheet, and how far a point is from its edge (negative inside), on a grid a little larger than the sheet.</summary>
    public sealed class SheetField
    {
        readonly Vector2 _min;
        readonly float _cell;
        readonly int _nx;
        readonly int _nz;
        readonly float[] _f;
        readonly float[] _h;
        readonly bool[] _wet;

        public SheetField(Vector2 min, float cell, int nx, int nz, float[] f, float[] h, bool[] wet)
        {
            _min = min;
            _cell = cell;
            _nx = nx;
            _nz = nz;
            _f = f;
            _h = h;
            _wet = wet;
        }

        /// <summary>Over water, or right beside such a point: the outermost ring of the grid has no say of its own.</summary>
        public bool Wet(Vector2 p)
        {
            int x = Mathf.RoundToInt((p.x - _min.x) / _cell);
            int z = Mathf.RoundToInt((p.y - _min.y) / _cell);
            for (int dz = -1; dz <= 1; dz++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    int u = x + dx;
                    int w = z + dz;
                    if (u >= 0 && w >= 0 && u < _nx && w < _nz && _wet[w * _nx + u])
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>The height at a point on the sheet, or up to <paramref name="beyond"/> metres past its edge; further out there is no answer.</summary>
        public bool Height(Vector2 p, float beyond, out float height)
        {
            height = 0f;
            float gx = (p.x - _min.x) / _cell;
            float gz = (p.y - _min.y) / _cell;
            int x = Mathf.FloorToInt(gx);
            int z = Mathf.FloorToInt(gz);
            if (x < 0 || z < 0 || x + 1 >= _nx || z + 1 >= _nz)
            {
                return false;
            }

            float tx = gx - x;
            float tz = gz - z;
            float sum = 0f;
            float weight = 0f;
            float edge = 0f;
            for (int dz = 0; dz < 2; dz++)
            {
                for (int dx = 0; dx < 2; dx++)
                {
                    int i = (z + dz) * _nx + x + dx;
                    float w = (dx == 0 ? 1f - tx : tx) * (dz == 0 ? 1f - tz : tz);
                    edge += w * _f[i];
                    if (float.IsNaN(_h[i]))
                    {
                        continue;
                    }

                    sum += w * _h[i];
                    weight += w;
                }
            }

            if (edge > beyond || weight < 0.01f)
            {
                return false;
            }

            height = sum / weight;
            return true;
        }
    }
}
