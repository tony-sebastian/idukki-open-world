using Idukki.Rules.Water;
using OpenWorld.World;
using UnityEngine;

namespace Idukki.Animals
{
    /// <summary>The banks and the water round a crocodile, as it looks for somewhere to go. Which places suit it is the rule's (CrocodilePlaces).</summary>
    static class CrocodileSurroundings
    {
        public static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        /// <summary>How deep the water is at a place; nothing where there is none.</summary>
        public static float Deep(Vector3 at, out Water water)
        {
            if (!WaterMap.Find(at, out water))
            {
                return 0f;
            }

            return water.Surface - Ground.Height(new Vector3(at.x, water.Surface, at.z), water.Surface);
        }

        public static bool Dives(Vector3 at) => Deep(at, out _) > CrocodilePlaces.DivesIn;

        /// <summary>Some deep place no further than so much from its home; its home if there is none.</summary>
        public static Vector3 Somewhere(Vector3 home, float far)
        {
            for (int k = 0; k < 6; k++)
            {
                Vector3 to = home + new Vector3(Random.Range(-far, far), 0f, Random.Range(-far, far));
                if (Dives(to))
                {
                    return to;
                }
            }

            return home;
        }

        public static bool NearestWater(Vector3 from, out Vector3 at)
        {
            for (int k = 0; k < 80; k++) // ten rings of eight places, each two metres further out
            {
                at = from + Quaternion.Euler(0f, k % 8 * 45f, 0f) * Vector3.forward * (2f + k / 8 * 2f);
                if (Dives(at))
                {
                    return true;
                }
            }

            at = default;
            return false;
        }

        public static bool Bank(Vector3 from, out Vector3 at)
        {
            at = default;
            if (!WaterMap.Find(from, out Water w))
            {
                return false;
            }

            for (int k = 0; k < 24; k++)
            {
                at = from + Quaternion.Euler(0f, k * 45f + 10f, 0f) * Vector3.forward * (3f + k * 0.8f);
                at.y = Ground.Height(new Vector3(at.x, w.Surface, at.z), w.Surface);
                if (CrocodilePlaces.IsABank(at.y - w.Surface, Uneven(at)))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Of the ways round it, the best that leads away from him and has water all along; its home if there is none.</summary>
        public static Vector3 AwayFrom(Vector3 him, Transform it, Vector3 home)
        {
            Vector3 at = it.position;
            Vector3 goal = home;
            float best = float.MinValue;
            for (int k = 0; k < 16; k++)
            {
                Vector3 way = Quaternion.Euler(0f, k * 22.5f, 0f) * it.forward;
                float open = Open(at, way);
                Vector3 end = at + way * open;
                float? good = CrocodilePlaces.WayOut(open, Flat(end, him), Vector3.Angle(it.forward, way), Flat(at + way * 1.5f, him));
                if (!(good > best))
                {
                    continue;
                }

                best = good.Value;
                goal = end;
            }

            return goal;
        }

        /// <summary>On land it lies as the ground does: which way is up there.</summary>
        public static Vector3 Up(Vector3 at, Transform it, float bed)
        {
            Vector3 f = it.forward;
            Vector3 r = it.right;
            float along = Ground.Height(at + f * 0.8f, bed) - Ground.Height(at - f * 0.8f, bed);
            float across = Ground.Height(at + r * 0.35f, bed) - Ground.Height(at - r * 0.35f, bed);
            Vector3 up = Vector3.Cross(new Vector3(f.x * 1.6f, along, f.z * 1.6f), new Vector3(r.x * 0.7f, across, r.z * 0.7f)).normalized;
            return up * Mathf.Sign(up.y);
        }

        static float Uneven(Vector3 at)
        {
            float right = Mathf.Abs(Ground.Height(at + Vector3.right, at.y) - at.y);
            float ahead = Mathf.Abs(Ground.Height(at + Vector3.forward, at.y) - at.y);
            return Mathf.Max(right, ahead);
        }

        // How far there is water to dive in that way, up to fifteen metres.
        static float Open(Vector3 at, Vector3 way)
        {
            float open = 0f;
            while (open < 15f && Dives(at + way * (open + 3f)))
            {
                open += 3f;
            }

            return open;
        }
    }
}
