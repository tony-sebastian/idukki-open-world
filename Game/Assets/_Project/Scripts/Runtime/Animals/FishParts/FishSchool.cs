using System.Collections.Generic;
using OpenWorld.Rules.Water;
using OpenWorld.World;
using UnityEngine;

namespace Idukki.Animals
{
    /// <summary>
    /// One school of fish. It wanders between deep places; each fish keeps its place in it, loosely, stays off the bed and under the surface (FishDepth), and
    /// flees from a swimmer or a crocodile (FishFright).
    /// </summary>
    sealed class FishSchool
    {
        const int Fewest = 8;
        const float Shallowest = 1.1f;
        const float StillBelow = 1.6f;

        readonly Fish[] _all;
        readonly float _pace;
        Vector3 _goal;
        float _bed;
        float _until;
        float _fright;

        FishSchool(Vector3 middle, float surface, float bed, int most)
        {
            Kind = Random.value < 0.6f ? 0 : 1;
            Middle = middle;
            Surface = surface;
            _goal = middle;
            _bed = bed;
            _pace = Random.Range(0.25f, 0.8f);
            _all = new Fish[Random.Range(Fewest, most + 1)];
            float size = Kind == 0 ? Random.Range(0.26f, 0.75f) : Random.Range(0.16f, 0.32f);
            for (int i = 0; i < _all.Length; i++)
            {
                _all[i] = Hatch(size);
            }
        }

        /// <summary>Which of the two sorts they are.</summary>
        public int Kind { get; }

        public Vector3 Middle { get; private set; }

        public float Surface { get; private set; }

        public IReadOnlyList<Fish> All => _all;

        /// <summary>A school at a place, if the water there is deep and quiet enough; otherwise none.</summary>
        public static FishSchool At(Vector3 place, int most)
        {
            if (!Deep(place, out Water water, out float bed))
            {
                return null;
            }

            float height = Mathf.Lerp(bed, water.Surface, Random.Range(0.35f, 0.75f));
            return new FishSchool(new Vector3(place.x, height, place.z), water.Surface, bed, most);
        }

        public float Over(Fish fish) => fish.At.y - Ground.Height(fish.At, _bed);

        public void Swim(List<Vector3> feared, float dt)
        {
            _until -= dt;
            _fright = Mathf.Max(0f, _fright - dt * 0.5f);
            if (_until <= 0f || (_goal - Middle).sqrMagnitude < 1f)
            {
                Choose();
            }

            GoOn(dt);
            Vector3 way = (_goal - Middle).normalized;
            Quaternion turned = Quaternion.LookRotation(way == Vector3.zero ? Vector3.forward : way);
            for (int i = 0; i < _all.Length; i++)
            {
                Swim(ref _all[i], Middle + turned * _all[i].Place + Sway(i) * 0.35f, feared, dt);
            }
        }

        static bool Deep(Vector3 at, out Water water, out float bed)
        {
            bed = 0f;
            if (!WaterMap.Find(at, out water))
            {
                return false;
            }

            at.y = water.Surface;
            bed = Ground.Height(at, water.Surface);
            return water.Surface - bed > Shallowest && water.Flow.magnitude < StillBelow;
        }

        static Vector3 Sway(int i)
        {
            float t = Time.time;
            return new Vector3(Mathf.Sin(t * 0.37f + i), 0.4f * Mathf.Sin(t * 0.53f + i * 2f), Mathf.Cos(t * 0.41f + i * 1.7f));
        }

        Fish Hatch(float size)
        {
            Vector3 place = Random.insideUnitSphere * (0.6f + size * 2.4f);
            place.y *= 0.4f;
            return new Fish
            {
                Place = place,
                At = Kept(Middle, _bed),
                Asked = new Vector2(Middle.x, Middle.z),
                Velocity = Random.insideUnitSphere * 0.2f,
                Size = size * Random.Range(0.8f, 1.2f),
                Stroke = Random.value * 6f,
                Bright = Random.Range(0.75f, 1.1f),
                Bed = _bed,
            };
        }

        void Choose()
        {
            _until = Random.Range(4f, 10f);
            for (int k = 0; k < 5; k++)
            {
                Vector3 to = Middle + new Vector3(Random.Range(-9f, 9f), 0f, Random.Range(-9f, 9f));
                if (!Deep(to, out Water w, out float bed))
                {
                    continue;
                }

                to.y = Mathf.Lerp(bed + 0.3f, w.Surface - 0.4f, Random.Range(0.3f, 0.8f));
                _goal = to;
                return;
            }
        }

        void GoOn(float dt)
        {
            Vector3 step = Vector3.MoveTowards(Middle, _goal, _pace * (1f + 3f * _fright) * dt);
            if (!Deep(step, out Water water, out float bed))
            {
                _goal = Middle;
                return;
            }

            Middle = step;
            Surface = water.Surface;
            _bed = bed;
        }

        void Swim(ref Fish f, Vector3 place, List<Vector3> feared, float dt)
        {
            Vector3 want = Vector3.ClampMagnitude(place - f.At, 1f) * (0.45f + _pace) + Away(f.At, feared, out bool flees);
            if (flees)
            {
                _fright = 1f;
            }

            want = Vector3.ClampMagnitude(want, FishFright.Fastest(flees));
            f.Velocity = Vector3.MoveTowards(f.Velocity, want, FishFright.Quickens(flees) * dt);
            Move(ref f, f.At + f.Velocity * dt);
            f.Stroke += dt * FishFright.Tail(f.Velocity.magnitude, f.Size);
        }

        // Where it is too shallow it does not go; near the bed it turns back to the others.
        void Move(ref Fish f, Vector3 next)
        {
            float bed = f.Bed;
            if (FishDepth.LooksAgain(next.x - f.Asked.x, next.z - f.Asked.y))
            {
                bed = Ground.Height(next, _bed);
                f.Asked = new Vector2(next.x, next.z);
            }

            if (FishDepth.TooShallow(bed, Surface))
            {
                next = f.At;
                f.Asked = new Vector2(float.MaxValue, 0f);
            }
            else
            {
                f.Bed = bed;
            }

            if (FishDepth.Turns(next.y, bed, Surface))
            {
                f.Velocity = Vector3.Lerp(f.Velocity, (Middle - f.At).normalized, 0.2f);
            }

            f.At = Kept(next, f.Bed);
        }

        Vector3 Kept(Vector3 at, float bed) => new Vector3(at.x, FishDepth.Kept(at.y, bed, Surface), at.z);

        static Vector3 Away(Vector3 at, List<Vector3> feared, out bool flees)
        {
            Vector3 away = Vector3.zero;
            flees = false;
            foreach (Vector3 danger in feared)
            {
                Vector3 off = at - danger;
                float metres = off.magnitude;
                if (!FishFright.Flees(metres))
                {
                    continue;
                }

                flees = true;
                off.y *= 0.3f;
                away += off.normalized * FishFright.Away(metres);
            }

            return away;
        }

        public struct Fish
        {
            public Vector3 At;
            public Vector3 Velocity;

            /// <summary>Its place in the school, from the middle.</summary>
            public Vector3 Place;
            public float Size;
            public float Stroke;
            public float Bright;

            /// <summary>The bed under it, where it was last asked for.</summary>
            public float Bed;
            public Vector2 Asked;
        }
    }
}
