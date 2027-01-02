using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Idukki.Player;
using NUnit.Framework;
using OpenWorld.Player;
using OpenWorld.Vehicles;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Idukki.Tests.Play
{
    public sealed partial class DrivingPlayTests
    {
        [UnityTest]
        public IEnumerator AnOverturnedVehicleIsPushedBackOntoItsWheels()
        {
            yield return OnFoot();
            VehicleController auto = _auto;
            Assert.IsNotNull(auto, "an auto");
            foreach (VehicleController vehicle in new[] { _vehicle, auto })
            {
                if (vehicle == auto)
                {
                    Transform yard = Idukki.World.House.All.First(h => h.Price == 0).Parking;
                    _vehicle.Teleport(yard.position, yard.rotation);
                } // out of the way
                foreach (float lean in new[] { 90f, -90f, 180f })
                {
                    vehicle.gameObject.SetActive(true);
                    vehicle.Teleport(_startPosition + Vector3.up * 1.6f, _startRotation * Quaternion.Euler(0f, 0f, lean));
                    yield return Seconds(2.5f);
                    string what = $"{vehicle.Spec.Name} rolled {lean:0} degrees";
                    if (!VehicleRighting.Overturned(vehicle))
                    {
                        continue; // it fell back onto its wheels by itself
                    }

                    _player
                        .GetComponent<PlayerWalker>()
                        .Teleport(VehicleRighting.Stand(vehicle, VehicleRighting.PushFrom(vehicle)) + Vector3.up * 0.1f, 0f);
                    yield return Seconds(0.4f);
                    Assert.IsFalse(_player.CanGetIn, what + ": nobody gets into it like that");
                    Assert.IsTrue(_player.CanRight, what + ": it can be pushed over");
                    yield return Tap(Key.F);
                    Assert.IsTrue(_player.Righting, what);
                    yield return Seconds(5f);
                    Assert.IsFalse(_player.Righting, what + ": done");
                    Assert.Greater(vehicle.transform.up.y, 0.9f, what + ": it stands on its wheels");
                    Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current);
                    Assert.Less(Vector3.Distance(vehicle.transform.position, _player.transform.position), 5f, what + ": and is beside him");
                    vehicle.Teleport(
                        _startPosition + Vector3.up * 0.3f + _startRotation * Vector3.forward * (vehicle == auto ? 14f : 0f),
                        _startRotation
                    );
                    yield return Seconds(1f);
                }
            }
        }

        /// <summary>A stretch of road that goes up: how steeply, and its points from the foot to the top.</summary>
        readonly struct Climb
        {
            public const int Long = 12; // points of a road

            public Climb(Vector3[] road, int from, int way, float grade)
            {
                Points = Enumerable.Range(0, Long + 1).Select(k => road[from + way * k]).ToArray();
                Grade = grade;
            }

            public float Grade { get; }
            public Vector3[] Points { get; }
            public Vector3 Foot => Points[0];
            public Vector3 Top => Points[Long];

            public Vector3 Ahead(Vector3 at)
            {
                Vector3[] points = Points;
                int here = Enumerable.Range(0, points.Length).OrderBy(k => (points[k] - at).sqrMagnitude).First();
                return points[Mathf.Min(Long, here + 3)];
            }
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator JeepAndAutoClimbTheSteepestRoadsOfTheMapFromAStandstillInFirst()
        {
            Assert.IsNotNull(_auto, "an auto");
            List<Climb> climbs = TheSteepest(4);
            Assert.Greater(
                climbs[0].Grade,
                0.15f,
                "there is a steep road to try (the good roads of the small map are gentler; its steep way is the off-road track)"
            );
            Vector3 home = _vehicle.transform.position;
            var failed = new List<string>();
            yield return DrivesUp(_vehicle, climbs, failed);
            _vehicle.Teleport(home + Vector3.up * 0.4f, _startRotation);
            yield return Seconds(0.5f);
            if (!_auto)
            {
                // The first drive may have taken the auto's own square out of the world for a while.
                yield return Seconds(1f);
                _auto = TheAutoAtTheStart();
            }

            yield return DrivesUp(_auto, climbs, failed);
            _auto.Teleport(home + Vector3.up * 0.4f + Vector3.forward * 14f, _startRotation);
            yield return Seconds(0.5f);
            _player.GetInto(_vehicle);
            Assert.IsEmpty(string.Join("; ", failed));
        }

        // Of the road by the start, apart from one another by 80 m.
        static List<Climb> TheSteepest(int count)
        {
            Vector3[] p = Object
                .FindObjectsByType<OpenWorld.World.RoadSamples>()
                .OrderBy(r => r.Points.Length == 0 ? float.MaxValue : r.Points.Min(q => (q - _startPosition).sqrMagnitude))
                .First()
                .Points;
            var chosen = new List<Climb>();
            foreach (Climb c in Climbs(p).OrderByDescending(c => c.Grade))
            {
                if (chosen.Count < count && chosen.All(o => (o.Foot - c.Foot).sqrMagnitude > 6400f))
                {
                    chosen.Add(c);
                }
            }

            return chosen;
        }

        // Every stretch that is of one piece and straight enough to need no steering.
        static IEnumerable<Climb> Climbs(Vector3[] p)
        {
            for (int i = 0; i + Climb.Long < p.Length; i++)
            {
                int from = i;
                Vector3 d = p[i + Climb.Long] - p[i];
                float flat = new Vector2(d.x, d.z).magnitude;
                if (flat >= 20f && Enumerable.Range(0, Climb.Long).All(k => (p[from + k + 1] - p[from + k]).sqrMagnitude < 16f))
                {
                    yield return d.y > 0f ? new Climb(p, i, 1, d.y / flat) : new Climb(p, i + Climb.Long, -1, -d.y / flat);
                }
            }
        }

        IEnumerator DrivesUp(VehicleController vehicle, List<Climb> climbs, List<string> failed)
        {
            foreach (Climb c in climbs)
            {
                _player.GetInto(vehicle);
                vehicle.Teleport(c.Foot + Vector3.up * 0.6f, Quaternion.LookRotation((c.Points[3] - c.Foot).normalized));
                yield return Seconds(1.5f);
                int changes = 0;
                int gear = vehicle.Gear;
                float nearest = 99f;
                for (int i = 0; i < 60 * 14 && nearest > 4f; i++)
                {
                    SteerTowards(vehicle, c.Ahead(vehicle.transform.position));
                    yield return Frame();
                    nearest = Mathf.Min(nearest, Vector3.Distance(vehicle.transform.position, c.Top));
                    changes += vehicle.Gear == gear ? 0 : 1;
                    gear = vehicle.Gear;
                }

                Hold();
                if (nearest > 6f || changes > 2)
                {
                    failed.Add(
                        $"{vehicle.Spec.Name} on {c.Grade * 100f:0}% at {c.Foot}: stopped {nearest:0.0} m short, {changes} gear changes, gear "
                            + $"{vehicle.Gear}, {vehicle.EngineRpm:0} rpm, {vehicle.SpeedKmh:0} km/h"
                    );
                }
            }
        }

        // Full throttle, and drive like somebody: look a few metres up the road and turn towards it.
        void SteerTowards(VehicleController vehicle, Vector3 to)
        {
            Vector3 aim = to - vehicle.transform.position;
            aim.y = 0f;
            Vector3 nose = vehicle.transform.forward;
            nose.y = 0f;
            float off = Vector3.SignedAngle(nose, aim, Vector3.up) - vehicle.SteerAngle * 0.6f;
            if (off > 4f)
            {
                Hold(Key.W, Key.D);
            }
            else if (off < -4f)
            {
                Hold(Key.W, Key.A);
            }
            else
            {
                Hold(Key.W);
            }
        }
    }
}
