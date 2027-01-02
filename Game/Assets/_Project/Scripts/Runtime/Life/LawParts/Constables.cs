using System.Collections.Generic;
using System.Linq;
using OpenWorld.People;
using OpenWorld.Rules.People;
using OpenWorld.World;
using UnityEngine;

namespace Idukki.Life
{
    /// <summary>The constables who are after him on foot: they get down from a jeep or come out of the trees, and walk off when it is over.</summary>
    sealed class Constables
    {
        const float WalkSpeed = 1.47f;
        const float WalksOff = 60f;
        const float ComesFrom = 65f; // metres off, when there is no road near him
        const float Eyes = 1.6f;

        readonly GameObject[] _kinds;
        readonly List<Person> _all = new List<Person>();

        public Constables(GameObject[] kinds)
        {
            _kinds = kinds;
        }

        public IReadOnlyList<Person> All => _all;

        public bool See(Vector3 head) => _all.Any(o => !o.Down && Sight.Clear(o.transform.position + Vector3.up * Eyes, head));

        /// <summary>Whether one who is on his feet is so near.</summary>
        public bool StandWithin(Vector3 him, float metres) => _all.Any(o => !o.Down && Near(o, him, metres));

        public bool AnyWithin(Vector3 him, float metres) => _all.Any(o => Near(o, him, metres));

        /// <summary>Who has died or been left far behind is no longer one of them.</summary>
        public void Count(Vector3 him)
        {
            _all.RemoveAll(o => !o || o.Dead);
            foreach (Person o in _all.FindAll(o => Left(o, him)))
            {
                Object.Destroy(o.gameObject);
            }

            _all.RemoveAll(o => Left(o, him));
        }

        public void GoHome()
        {
            foreach (Person o in _all.FindAll(o => o && !o.Dead))
            {
                o.Chase(false);
                o.GetDown(o.transform.position, o.transform.position + o.transform.forward * WalksOff);
            }

            _all.Clear();
        }

        /// <summary>So many get down at both sides of a jeep, the third behind it.</summary>
        public void GetDownFrom(Transform jeep, int men)
        {
            for (int i = 0; i < men; i++)
            {
                var beside = new Vector3(i % 2 == 0 ? 1.7f : -1.7f, 0.2f, i == 2 ? -2.2f : 0.2f);
                Add(jeep.TransformPoint(beside), jeep.eulerAngles.y);
            }
        }

        /// <summary>No road near him: two come on foot, out of the trees.</summary>
        public void ComeOnFoot(Vector3 him)
        {
            for (int i = 0; i < 2; i++)
            {
                Vector2 way = Random.insideUnitCircle.normalized;
                Vector3 above = him + new Vector3(way.x * ComesFrom, 60f, way.y * ComesFrom);
                bool ground = Physics.Raycast(above, Vector3.down, out RaycastHit hit, 160f, ~0, QueryTriggerInteraction.Ignore);
                if (ground && !InView.Sees(hit.point))
                {
                    Add(hit.point, MapHeading(-way));
                }
            }
        }

        static float MapHeading(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;

        static bool Near(Person o, Vector3 him, float metres) => Vector3.Distance(o.transform.position, him) < metres;

        static bool Left(Person o, Vector3 him) => Pursuit.IsLeftBehind(Vector3.Distance(o.transform.position, him));

        void Add(Vector3 at, float heading)
        {
            GameObject kind = _kinds[_all.Count % _kinds.Length];
            var o = Object.Instantiate(kind, at, Quaternion.Euler(0f, heading, 0f)).GetComponent<Person>();
            o.name = "Constable";
            o.Configure(Person.Role.Police, Random.Range(0, 40), false, Vector3.zero, WalkSpeed);
            o.Chase(true);
            _all.Add(o);
        }
    }
}
