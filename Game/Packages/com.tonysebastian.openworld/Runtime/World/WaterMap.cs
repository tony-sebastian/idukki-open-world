using System;
using System.Collections.Generic;
using OpenWorld.Rules.Water;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>
    /// Where the water is: a point on the middle of every river and stream every two metres, with the height of its surface and how wide it is. Anything
    /// that can get wet asks here (a person wading or swimming, a vehicle in a ford). What lies between the points is the rule's (Rules/Water/WaterCourse).
    /// </summary>
    public sealed partial class WaterMap : MonoBehaviour
    {
        [AutoStaticsCleanup]
        static readonly List<WaterMap> Loaded = new List<WaterMap>();

        /// <summary>x, surface height, z, half the width of the water.</summary>
        [SerializeField]
        Vector4[] _points = Array.Empty<Vector4>();

        [SerializeField]
        bool _lake;

        bool _placed;
        WaterCourse _course;

        /// <summary>The water that is loaded: the streams of each square near the player, and the lakes.</summary>
        public static IReadOnlyList<WaterMap> All => Loaded;

        /// <summary>In the scene.</summary>
        public Vector4[] Points
        {
            get
            {
                Place();
                return _points;
            }
        }

        WaterCourse Course => _course ??= new WaterCourse(Array.ConvertAll(Points, p => new System.Numerics.Vector4(p.x, p.y, p.z, p.w)));

        /// <summary>The surface of the water at a place, whichever square it is in.</summary>
        public static bool Find(Vector3 at, out float height)
        {
            bool found = Find(at, out Water water);
            height = water.Surface;
            return found;
        }

        /// <summary>The water at a place, whichever square it is in.</summary>
        public static bool Find(Vector3 at, out Water water)
        {
            foreach (WaterMap m in Loaded)
            {
                if (m.At(at, out water))
                {
                    return true;
                }
            }

            water = default;
            return false;
        }

        public void Configure(Vector4[] points, bool lake = false)
        {
            _points = points;
            _lake = lake;
            _course = null;
            _placed = false;
        }

        /// <summary>Every known point of the water within so many metres, with how steeply it falls there (metres per metre).</summary>
        public void Around(Vector3 at, float within, Action<Vector4, float> found)
        {
            Course.Around(at.x, at.z, within, i => found(_points[i], Course.Slope(i)));
        }

        /// <summary>The height of the water's surface at a point on the map, if there is water there. The bed may still be above it: compare with the
        /// ground.</summary>
        public bool SurfaceAt(Vector3 at, out float height)
        {
            bool found = At(at, out Water water);
            height = water.Surface;
            return found;
        }

        void OnEnable()
        {
            Loaded.Add(this);
            Place();
        }

        void OnDisable() => Loaded.Remove(this);

        // The points were written in the metres of the square; from here on they are where the square is.
        void Place()
        {
            if (_placed)
            {
                return;
            }

            _placed = true;
            _course = null;
            Vector4 at = transform.position;
            for (int i = 0; i < _points.Length; i++)
            {
                _points[i] += at;
            }
        }

        bool At(Vector3 at, out Water water)
        {
            water = default;
            if (!(Course.At(at.x, at.z) is { } here))
            {
                return false;
            }

            water = new Water(here.Surface, new Vector3(here.Flow.X, 0f, here.Flow.Y), here.HalfWidth, _lake);
            return true;
        }
    }
}
