using System.Collections.Generic;
using System.Linq;
using OpenWorld.Rules.Nature;
using OpenWorld.Vehicles;
using OpenWorld.World;
using UnityEngine;

namespace Idukki.Nature
{
    /// <summary>The birds that stand about on the ground (Rules/Nature/OnTheGround), until somebody comes near and they take off.</summary>
    public sealed class BirdFlocks
    {
        const int PlacesTried = 6;

        readonly Transform _parent;
        readonly BirdParties _sky;
        readonly System.Random _dice;
        readonly List<Flock> _flocks = new List<Flock>();
        float _wait = 2f;

        public BirdFlocks(Transform parent, BirdParties sky, System.Random dice)
        {
            _parent = parent;
            _sky = sky;
            _dice = dice;
        }

        public int Count => _flocks.Sum(f => f.Birds.Count);

        /// <summary>How often some have been put to flight.</summary>
        public int TakenOff { get; private set; }

        /// <param name="watcher">From where they are seen.</param>
        /// <param name="him">Where he is himself: it is he they mind, not the camera behind him.</param>
        /// <param name="fair">It is light and does not pour: otherwise they are off to their trees.</param>
        public void Step(IReadOnlyList<BirdLife.Kind> kinds, Vector3 watcher, Vector3 him, bool fair, float now, float dt)
        {
            _wait -= dt;
            if (_wait <= 0f)
            {
                _wait = 3f + Dice() * 6f;
                if (fair && _flocks.Count < OnTheGround.FlocksAtMost)
                {
                    Settle(kinds, watcher, now);
                }
            }

            for (int i = _flocks.Count - 1; i >= 0; i--)
            {
                if (StepOne(_flocks[i], watcher, him, fair, now, dt))
                {
                    _flocks.RemoveAt(i);
                }
            }
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        static bool WaterNear(Vector3 at)
        {
            for (int k = 0; k < 8; k++)
            {
                if (WaterMap.Find(at + Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward * 22f, out float _))
                {
                    return true;
                }
            }

            return false;
        }

        // Pecks, looks up, takes a few steps, turns.
        static void Potter(Standing b, Flock f, float now, float dt)
        {
            float seed = b.Bird.Seed;
            float t = now * 0.45f + seed;
            float pecks = OnTheGround.Pecks(Mathf.PerlinNoise(t, seed), now, seed);
            float steps = OnTheGround.Steps(Mathf.PerlinNoise(seed, t * 0.7f));
            Vector3 p = b.Bird.Root.position;
            Vector3 way = Quaternion.Euler(0f, b.Heading, 0f) * Vector3.forward;
            bool strays = Flat(p + way - f.Centre) > OnTheGround.KeepsWithin;
            b.Heading += OnTheGround.Turns(Mathf.PerlinNoise(t * 0.5f, 7f + seed), steps, strays) * dt;
            p += way * (0.35f * steps * dt);
            if (steps > 0.1f && (Time.frameCount + (int)seed) % 6 == 0)
            {
                b.Ground = Mathf.Lerp(b.Ground, BirdLife.Ground(p), 0.6f);
            }

            p.y = b.Ground + f.Kind.Legs + Mathf.Abs(Mathf.Sin(now * 9f + seed)) * 0.012f * steps;
            b.Bird.Root.SetPositionAndRotation(p, Quaternion.Euler(-14f + pecks * 52f, b.Heading, 0f));
        }

        // True when it is gone from the ground.
        bool StepOne(Flock f, Vector3 watcher, Vector3 him, bool fair, float now, float dt)
        {
            if (OnTheGround.IsForgotten(Flat(f.Centre - watcher)))
            {
                foreach (Standing b in f.Birds)
                {
                    b.Bird.Destroy();
                }

                return true;
            }

            if (Startled(f, him, out Vector3 from) || now > f.Until || !fair)
            {
                Vector3 way = f.Centre - from;
                way.y = 0f;
                way = Quaternion.Euler(0f, (Dice() - 0.5f) * 50f, 0f) * (way.sqrMagnitude < 0.01f ? Vector3.forward : way.normalized);
                _sky.TakeOff(f.Kind, f.Birds.Select(b => b.Bird), f.Centre, way);
                TakenOff++;
                return true;
            }

            foreach (Standing b in f.Birds)
            {
                Potter(b, f, now, dt);
            }

            return false;
        }

        // The bird nearest to him flies up, and the others with it.
        bool Startled(Flock f, Vector3 him, out Vector3 from)
        {
            from = him;
            float nearest = float.MaxValue;
            foreach (Standing b in f.Birds)
            {
                nearest = Mathf.Min(nearest, Flat(b.Bird.Root.position - him));
            }

            if (OnTheGround.StartledBySomebody(nearest, him.y - f.Centre.y))
            {
                return true;
            }

            foreach (VehicleController v in VehicleController.All)
            {
                if (!v || !OnTheGround.StartledByAVehicle(Vector3.Distance(v.transform.position, f.Centre), v.Velocity.magnitude))
                {
                    continue;
                }

                from = v.transform.position;
                return true;
            }

            from = f.Centre - new Vector3(Dice() - 0.5f, 0f, Dice() - 0.5f);
            return false;
        }

        // Somewhere open and not too steep, in sight but not near; by the water for those that like it.
        void Settle(IReadOnlyList<BirdLife.Kind> kinds, Vector3 watcher, float now)
        {
            int which = Flight.Pick(kinds.Select(k => k.Prefab ? k.Lands : 0f).ToList(), Dice());
            if (which < 0)
            {
                return;
            }

            BirdLife.Kind kind = kinds[which];
            for (int go = 1; go <= PlacesTried; go++)
            {
                float a = Dice() * Mathf.PI * 2f;
                float r = Mathf.Lerp(32f, 85f, Dice());
                Vector3 at = watcher + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                at.y = BirdLife.Ground(at);
                if (
                    !Suits(at, watcher)
                    || !OnTheGround.SettlesHere(kind.LandsByWater, kind.LandsByWater && WaterNear(at), go == PlacesTried, Dice())
                )
                {
                    continue;
                }

                Flock flock = Make(kind, at, now + 40f + Dice() * 90f);
                if (flock.Birds.Count > 0)
                {
                    _flocks.Add(flock);
                }

                return;
            }
        }

        static bool Suits(Vector3 at, Vector3 watcher)
        {
            bool under = WaterMap.Find(at + Vector3.up * 0.2f, out float level) && level > at.y - 0.05f;
            bool open =
                Physics.Raycast(at + Vector3.up * 12f, Vector3.down, out RaycastHit hit, 14f, ~0, QueryTriggerInteraction.Ignore)
                && hit.collider is TerrainCollider
                && hit.point.y <= at.y + 0.4f; // not in a tree, not on a roof or the road
            return OnTheGround.Suits(at.y - watcher.y, open, hit.normal.y, under);
        }

        Flock Make(BirdLife.Kind kind, Vector3 at, float until)
        {
            var flock = new Flock
            {
                Kind = kind,
                Centre = at,
                Until = until,
            };
            int count = Flight.PartyOf(kind.PartyMin, kind.PartyMax, Dice());
            for (int i = 0; i < count; i++)
            {
                Bird bird = Bird.Make(kind, _parent, _dice);
                if (bird == null)
                {
                    continue;
                }

                Vector3 p = at + new Vector3(Dice() * 7f - 3.5f, 0f, Dice() * 7f - 3.5f);
                p.y = BirdLife.Ground(p);
                var one = new Standing
                {
                    Bird = bird,
                    Heading = Dice() * 360f,
                    Ground = p.y,
                };
                bird.Root.SetPositionAndRotation(p + Vector3.up * kind.Legs, Quaternion.Euler(-14f, one.Heading, 0f));
                bird.Fold(true);
                flock.Birds.Add(one);
            }

            return flock;
        }

        float Dice() => (float)_dice.NextDouble();

        sealed class Standing
        {
            public Bird Bird { get; set; }
            public float Heading { get; set; }
            public float Ground { get; set; }
        }

        sealed class Flock
        {
            public List<Standing> Birds { get; } = new List<Standing>();
            public BirdLife.Kind Kind { get; set; }
            public Vector3 Centre { get; set; }
            public float Until { get; set; }
        }
    }
}
