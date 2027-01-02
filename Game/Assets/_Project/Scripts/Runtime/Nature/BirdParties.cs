using System.Collections.Generic;
using System.Linq;
using OpenWorld.Core;
using OpenWorld.Rules.Nature;
using UnityEngine;

namespace Idukki.Nature
{
    /// <summary>The birds in the air: parties that cross the sky, and those that circle on still wings. How they fly is the rules'
    /// (Rules/Nature/Flight).</summary>
    public sealed class BirdParties
    {
        const float Banks = 22f;

        readonly Transform _parent;
        readonly System.Random _dice;
        readonly List<Party> _parties = new List<Party>();

        public BirdParties(Transform parent, System.Random dice)
        {
            _parent = parent;
            _dice = dice;
        }

        public int Count => _parties.Sum(p => p.Birds.Count);

        public IEnumerable<(BirdLife.Kind kind, Bird bird, float rise)> All =>
            _parties.SelectMany(p => p.Birds.Select(b => (p.Kind, b.Bird, p.Rise)));

        /// <summary>A party sets off: from the edge of sight across the watcher, or onto its circle over him.</summary>
        public void Launch(BirdLife.Kind kind, Vector3 around, float sight)
        {
            float bearing = Dice() * Mathf.PI * 2f;
            var party = new Party
            {
                Kind = kind,
                Rise = 1f,
                Height = Between(kind.HeightMin, kind.HeightMax),
            };
            party.Position = around + Round(bearing) * (kind.Soars ? Between(20f, 90f) : sight);
            party.Heading = Round(bearing + Mathf.PI + (Dice() - 0.5f) * 0.9f); // a little to one side of the watcher
            int count = Flight.PartyOf(kind.PartyMin, kind.PartyMax, Dice());
            for (int i = 0; i < count; i++)
            {
                Bird bird = Bird.Make(kind, _parent, _dice);
                if (bird == null)
                {
                    continue;
                }

                var one = new Flying { Bird = bird, Offset = Flight.PlaceInTheParty(i, Dice(), Dice(), Dice()).ToEngine() };
                if (kind.Soars)
                {
                    one.Soars = new Soaring(
                        Dice() * Mathf.PI * 2f,
                        Between(35f, 85f),
                        Between(kind.HeightMin, kind.HeightMax),
                        Dice() < 0.5f ? 1f : -1f,
                        bird.Seed
                    );
                }

                party.Birds.Add(one);
            }

            if (party.Birds.Count > 0)
            {
                _parties.Add(party);
            }
        }

        /// <summary>Birds that stood on the ground take off all together, climbing hard until they are over the trees.</summary>
        public void TakeOff(BirdLife.Kind kind, IEnumerable<Bird> birds, Vector3 from, Vector3 way)
        {
            Quaternion back = Quaternion.Inverse(Quaternion.LookRotation(way));
            var party = new Party
            {
                Kind = kind,
                Position = from,
                Heading = way,
                Height = Between(kind.HeightMin, kind.HeightMax),
            };
            foreach (Bird bird in birds)
            {
                bird.Fold(false);
                Vector3 place = back * (bird.Root.position - from);
                place.y = (Dice() - 0.5f) * 2f;
                party.Birds.Add(new Flying { Bird = bird, Offset = place });
            }

            _parties.Add(party);
        }

        public void Step(Vector3 watcher, float sight, float now, float dt)
        {
            for (int i = _parties.Count - 1; i >= 0; i--)
            {
                Party party = _parties[i];
                if (party.Kind.Soars)
                {
                    Circle(party, watcher, now, dt);
                }
                else if (Cross(party, watcher, sight, now, dt))
                {
                    _parties.RemoveAt(i);
                }
            }
        }

        static Vector3 Round(float radians) => new Vector3(Mathf.Cos(radians), 0f, Mathf.Sin(radians));

        static void Circle(Party party, Vector3 watcher, float now, float dt)
        {
            Vector3 pull = watcher - party.Position;
            pull.y = 0f;
            party.Position += pull.normalized * Soaring.Drifts(pull.magnitude, dt);
            foreach (Flying b in party.Birds)
            {
                b.Soars.Step(party.Kind.Speed, dt);
                Vector3 p = party.Position + b.Soars.Out.ToEngine();
                p.y = BirdLife.Ground(p) + b.Soars.High(now);
                Quaternion banked =
                    Quaternion.LookRotation(b.Soars.Way.ToEngine(), Vector3.up) * Quaternion.Euler(0f, 0f, Banks * b.Soars.Turn); // into the turn
                b.Bird.Root.SetPositionAndRotation(p, banked);
                b.Bird.Spread(b.Soars.Wings(now));
            }
        }

        // Over the watcher and out the other side; true when they are out of sight and gone.
        static bool Cross(Party party, Vector3 watcher, float sight, float now, float dt)
        {
            BirdLife.Kind kind = party.Kind;
            party.Rise = Flight.Risen(party.Rise, party.Height, dt);
            party.Position += party.Heading * (kind.Speed * Flight.Pace(party.Rise) * dt);
            if (new Vector2(party.Position.x - watcher.x, party.Position.z - watcher.z).magnitude > sight * 1.2f)
            {
                foreach (Flying b in party.Birds)
                {
                    b.Bird.Destroy();
                }

                return true;
            }

            bool climbs = party.Rise < 1f;
            float ground = BirdLife.Ground(party.Position);
            Quaternion facing = Quaternion.LookRotation(party.Heading, Vector3.up);
            foreach (Flying b in party.Birds)
            {
                Vector3 strays = Flight.Strays(now, b.Bird.Seed).ToEngine();
                Vector3 p = party.Position + facing * b.Offset + strays;
                p.y = Flight.Height(BirdLife.Ground(p), ground, party.Height, b.Offset.y + strays.y, party.Rise);
                bool beats = Flight.Beats(climbs, kind.Glides, Mathf.PerlinNoise(now * 0.35f, b.Bird.Seed));
                float wings = Flight.Wings(beats, climbs, now, kind.BeatsPerSecond, b.Bird.Phase, kind.BeatDegrees);
                b.Bird.Root.SetPositionAndRotation(p, facing * Quaternion.Euler(-wings * 0.04f - 24f * (1f - party.Rise), 0f, 0f));
                b.Bird.Spread(wings);
            }

            return false;
        }

        float Dice() => (float)_dice.NextDouble();

        float Between(float least, float most) => Mathf.Lerp(least, most, Dice());

        sealed class Flying
        {
            public Bird Bird { get; set; }
            public Vector3 Offset { get; set; }
            public Soaring Soars { get; set; }
        }

        // Rise: 0 as it leaves the ground, 1 at its height.
        sealed class Party
        {
            public List<Flying> Birds { get; } = new List<Flying>();
            public BirdLife.Kind Kind { get; set; }
            public Vector3 Position { get; set; }
            public Vector3 Heading { get; set; }
            public float Height { get; set; }
            public float Rise { get; set; }
        }
    }
}
