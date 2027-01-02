using System.Collections.Generic;
using System.Linq;
using OpenWorld.Rules.Vehicles;
using OpenWorld.World;
using UnityEngine;

namespace OpenWorld.Vehicles
{
    /// <summary>The road a driver has before him: the points he will pass, where on it he keeps, and the way to somebody he is after.</summary>
    public sealed class RoadAhead
    {
        const int Ahead = 26; // points of road kept in view: about 50 m
        const int AtMost = 140;
        const float OnOneAnother = 0.6f; // points of two roads that are as good as one place, in square metres

        readonly List<int> _way = new List<int>();
        readonly List<int> _scratch = new List<int>();
        readonly LineKeeping _line = new LineKeeping();
        readonly float _halfWidth;
        System.Random _chance = new System.Random(1);
        Vector3 _toEnd;
        int _from;

        public RoadAhead(float halfWidth) => _halfWidth = halfWidth;

        /// <summary>How many points lie before him.</summary>
        public int Count => _way.Count;

        /// <summary>The road ends before he can see far.</summary>
        public bool Ends => _way.Count < Ahead;

        /// <summary>How far over on the other side he is, and how far out at his own edge, 0 to 1.</summary>
        public float Over { get; set; }

        public float Edge { get; set; }

        static RoadGraph Road => RoadGraph.Instance;

        public Vector3 Point(int i) => Road.Point(_way[i]);

        public void Begin(int at, int towards, int seed)
        {
            _chance = new System.Random(seed);
            _line.Forget();
            _way.Clear();
            _way.Add(at);
            _way.Add(towards);
            _toEnd = Flat(Road.Point(towards) - Road.Point(at));
            _from = at;
            GoOn();
        }

        /// <summary>Where he keeps at a point of the way ahead.</summary>
        public Vector3 Lane(int i)
        {
            Vector3 mid = Point(i);
            Vector3 along = Flat(Point(Mathf.Min(_way.Count - 1, i + 2)) - Point(Mathf.Max(0, i - 2))).normalized;
            Vector3 into = Flat(mid - Point(Mathf.Max(0, i - 6)));
            Vector3 after = Flat(Point(Mathf.Min(_way.Count - 1, i + 6)) - mid);
            bool known = into.sqrMagnitude > 1f && after.sqrMagnitude > 1f;
            float left = known ? -Vector3.SignedAngle(into, after, Vector3.up) : 0f;
            return mid
                + new Vector3(-along.z, 0f, along.x) * AtTheWheel.LeftOfTheMiddle(Road.HalfWidth(_way[i]), _halfWidth, left, Over, Edge);
        }

        /// <summary>How far he is off the line he means to keep: the nearest piece of it, those he has just passed and those to come.</summary>
        public float Off(Vector3 me) => _line.Off(Line(Mathf.Min(8, _way.Count)), me.x, me.z);

        /// <summary>What lies behind him now is behind him.</summary>
        public void Pass(Vector3 me)
        {
            while (_way.Count > 2)
            {
                Vector3 first = Lane(1);
                Vector3 on = Flat(first - me);
                bool before = on.sqrMagnitude > 0.3f && Vector3.Dot(on, Flat(first - Lane(0))) > 0f && on.sqrMagnitude < 900f;
                if (before)
                {
                    break;
                }

                Drop(1);
            }

            // In a sharp turn he may already be nearer to where the road goes on than to the corner he has swung round.
            int nearest = 0,
                some = Mathf.Min(9, _way.Count - 2);
            for (int k = 1; k < some; k++)
            {
                if (Flat(Point(k) - me).sqrMagnitude < Flat(Point(nearest) - me).sqrMagnitude)
                {
                    nearest = k;
                }
            }

            if (nearest > 1)
            {
                Drop(nearest);
            }
        }

        /// <summary>The road goes on, some way or other.</summary>
        public void GoOn()
        {
            for (int hops = 0; _way.Count < Ahead && hops < 60; hops++)
            {
                _toEnd = AtTheEnd();
                int last = _way[^1];
                int on = Road.GoOn(_toEnd, _from, last, _chance, _scratch);
                if (on < 0 || _way.Contains(on))
                {
                    break;
                }

                _from = last;
                Append(on);
            }
        }

        /// <summary>
        /// The shortest way to a place from the point just ahead; off the road he makes for the nearest one. Where the road already lies
        /// behind him he goes round, as a driver would.
        /// </summary>
        public void Follow(Vector3 to, Transform he, float kmh)
        {
            var way = new List<int>();
            bool astray = Vector3.Distance(Point(0), he.position) > 12f;
            int keeps = astray ? 0 : Mathf.Min(2, _way.Count - 1);
            if (!Route.Find(Road, astray ? he.position + he.forward * 5f : Point(keeps), to, way) || way.Count < 2)
            {
                return;
            }

            Vector3 on = Flat(Road.Point(way[1]) - Road.Point(way[0]));
            if (!astray && Vector3.Angle(on, Flat(he.forward)) > 110f && kmh > 8f)
            {
                return;
            }

            _way.RemoveRange(keeps, _way.Count - keeps);
            way.ForEach(Append);
            if (_way.Count < 2)
            {
                _way.Clear();
                _way.AddRange(way);
            }

            if (_way.Count > AtMost)
            {
                _way.RemoveRange(AtMost, _way.Count - AtMost);
            }

            _toEnd = Point(_way.Count - 1) - Point(_way.Count - 2);
            _from = _way[^2];
        }

        /// <summary>How fast he may be for the sharpest bend ahead.</summary>
        public float ForTheBends()
        {
            float wanted = float.MaxValue;
            float gone = 0f;
            for (int k = 1; k + 4 < _way.Count; k++)
            {
                Vector3 b = Point(k);
                Vector3 ab = Flat(b - Point(Mathf.Max(0, k - 3)));
                Vector3 bc = Flat(Point(k + 3) - b);
                gone += Vector3.Distance(Point(k - 1), b);
                wanted = Mathf.Min(wanted, AtTheWheel.ForABend(Vector3.Angle(ab, bc), (ab.magnitude + bc.magnitude) * 0.5f, gone));
            }

            return wanted;
        }

        /// <summary>The spot on his lane so many metres off.</summary>
        public Vector3 Spot(Vector3 me, float reach)
        {
            Vector3 last = me;
            for (int i = 1; i < _way.Count; i++)
            {
                Vector3 p = Lane(i);
                reach -= Vector3.Distance(last, p);
                last = p;
                if (reach <= 0f)
                {
                    break;
                }
            }

            return last;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        IEnumerable<(float X, float Z)> Line(int points) => Enumerable.Range(0, points).Select(Lane).Select(p => (p.x, p.z));

        void Drop(int points)
        {
            _line.Pass(Line(points));
            _way.RemoveRange(0, points);
        }

        // Two roads meet in points that lie on one another; between those there is no direction to steer by.
        void Append(int point)
        {
            if (_way.Count > 0 && Flat(Road.Point(point) - Road.Point(_way[^1])).sqrMagnitude < OnOneAnother)
            {
                _way[^1] = point;
            }
            else
            {
                _way.Add(point);
            }
        }

        // The way he is going over the last few metres, not the last step: junction points of two roads lie on or near one another.
        Vector3 AtTheEnd()
        {
            Vector3 end = Point(_way.Count - 1);
            for (int k = _way.Count - 2; k >= 0; k--)
            {
                Vector3 d = Flat(end - Point(k));
                if (d.sqrMagnitude > 2.5f)
                {
                    return d;
                }
            }

            return _toEnd;
        }
    }
}
