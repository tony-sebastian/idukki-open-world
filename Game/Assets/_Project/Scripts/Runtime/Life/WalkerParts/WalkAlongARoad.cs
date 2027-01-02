using System.Collections.Generic;
using OpenWorld.People;
using OpenWorld.Rules.People;
using OpenWorld.World;
using UnityEngine;

namespace Idukki.Life
{
    /// <summary>One passer-by on his way: from point to point of the road, beside the tarmac, on the side he keeps to.</summary>
    sealed class WalkAlongARoad
    {
        const float BesideTheTarmac = 0.25f;
        const float TooShort = 0.2f;

        readonly float _side;
        int _from;
        int _to;
        Vector3 _way;
        Vector3 _was;
        float _stood;

        public WalkAlongARoad(int from, int to, Vector3 way, float side)
        {
            _from = from;
            _to = to;
            _way = way;
            _side = side;
        }

        public Person Who { get; private set; }

        /// <summary>He is out there and alive.</summary>
        public bool Goes => Who && !Who.Dead;

        /// <summary>Something else has hold of him: a fright, a fight, or he lies there.</summary>
        public bool Troubled => Who.Afraid || Who.Fights || Who.Down;

        /// <summary>Beside the road at the point he goes to.</summary>
        public Vector3 Spot
        {
            get
            {
                RoadGraph road = RoadGraph.Instance;
                Vector3 way = new Vector3(_way.x, 0f, _way.z).normalized;
                return road.Point(_to) + Vector3.Cross(Vector3.up, way) * (_side * (road.HalfWidth(_to) + BesideTheTarmac));
            }
        }

        /// <summary>Whether a piece of road leads anywhere: some points lie on one another.</summary>
        public static bool Leads(Vector3 way) => new Vector2(way.x, way.z).sqrMagnitude > TooShort;

        public void Begin(Person who)
        {
            Who = who;
            _was = who.transform.position;
            who.GoTo(Spot);
        }

        /// <summary>At the point he was going to he goes on to the next; at the end of the road, back again.</summary>
        public void Step(System.Random dice, List<int> scratch)
        {
            Vector3 to = Spot - Who.transform.position;
            to.y = 0f;
            if (!RoadWalkers.Arrived(to.magnitude))
            {
                return;
            }

            RoadGraph road = RoadGraph.Instance;
            int on = road.GoOn(_way, _from, _to, dice, scratch);
            if (on < 0)
            {
                _to = _from;
                _way = -_way;
                return;
            }

            Vector3 way = road.Point(on) - road.Point(_to);
            if (Leads(way))
            {
                _way = way;
            }

            _from = _to;
            _to = on;
            Who.GoTo(Spot);
        }

        /// <summary>One more look at him: whether he is taken off the road here.</summary>
        public bool TakenAway(Vector3 player, bool tooMany)
        {
            Vector3 at = Who.transform.position;
            _stood = RoadWalkers.Stood(_stood, Vector3.Distance(at, _was));
            _was = at;
            return RoadWalkers.TakenAway(Vector3.Distance(at, player), _stood, InView.Sees(at), tooMany);
        }
    }
}
