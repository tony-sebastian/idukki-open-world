using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Idukki.Player;
using Idukki.Vehicles;
using NUnit.Framework;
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

        [UnityTest, Timeout(900000)]
        public IEnumerator JeepAndAutoClimbTheSteepestRoadsOfTheMapFromAStandstillInFirst()
        {
            Vector3[] p = Object
                .FindObjectsByType<Idukki.World.RoadSamples>()
                .OrderBy(r => r.Points.Length == 0 ? float.MaxValue : r.Points.Min(q => (q - _startPosition).sqrMagnitude))
                .First()
                .Points;
            const int Run = 12;
            var climbs = new List<(float grade, int at, int way)>();
            for (int i = 0; i + Run < p.Length; i++)
            {
                bool one = true;
                for (int k = 0; k < Run && one; k++)
                {
                    one = (p[i + k + 1] - p[i + k]).sqrMagnitude < 16f;
                }

                if (!one)
                {
                    continue;
                }

                Vector3 d = p[i + Run] - p[i];
                float flat = new Vector2(d.x, d.z).magnitude;
                if (flat < 20f)
                {
                    continue;
                }

                climbs.Add((Mathf.Abs(d.y) / flat, d.y > 0f ? i : i + Run, d.y > 0f ? 1 : -1)); // straight enough to need no steering
            }
            VehicleController auto = _auto;
            Assert.IsNotNull(auto, "an auto");
            var chosen = new List<(float grade, int at, int way)>();
            foreach (var c in climbs.OrderByDescending(c => c.grade))
            {
                if (chosen.All(o => (p[o.at] - p[c.at]).sqrMagnitude > 6400f))
                {
                    chosen.Add(c);
                }

                if (chosen.Count == 4)
                {
                    break;
                }
            }
            Assert.Greater(
                chosen[0].grade,
                0.15f,
                "there is a steep road to try (the good roads of the small map are gentler; its steep way is the off-road track)"
            );
            Vector3 home = _vehicle.transform.position;
            string failed = "";
            foreach (bool threeWheels in new[] { false, true })
            {
                // The first drive may have taken the auto's own square out of the world for a while.
                if (threeWheels && !auto)
                {
                    yield return Seconds(1f);
                    auto = VehicleController.All.First(v => v && v.name.Contains("start"));
                }
                VehicleController vehicle = threeWheels ? auto : _vehicle;
                foreach (var c in chosen)
                {
                    Vector3 bottom = p[c.at];
                    Vector3 next = p[c.at + c.way * 3];
                    Vector3 up = (next - bottom).normalized;
                    _player.GetInto(vehicle);
                    vehicle.Teleport(bottom + Vector3.up * 0.6f, Quaternion.LookRotation(up));
                    yield return Seconds(1.5f);
                    int changes = 0;
                    int gear = vehicle.Gear;
                    Vector3 target = p[c.at + c.way * Run];
                    float nearest = 99f;
                    Hold(Key.W);
                    for (int i = 0; i < 60 * 14 && nearest > 4f; i++)
                    {
                        // Drive like somebody: look a few metres up the road and turn towards it.
                        int here = 0;
                        float close = 1e9f;
                        for (int k = 0; k <= Run; k++)
                        {
                            float d = (p[c.at + c.way * k] - vehicle.transform.position).sqrMagnitude;
                            if (d < close)
                            {
                                close = d;
                                here = k;
                            }
                        }
                        Vector3 aim = p[c.at + c.way * Mathf.Min(Run, here + 3)] - vehicle.transform.position;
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

                        yield return Frame();
                        nearest = Mathf.Min(nearest, Vector3.Distance(vehicle.transform.position, target));
                        if (vehicle.Gear != gear)
                        {
                            gear = vehicle.Gear;
                            changes++;
                        }
                    }
                    Hold();
                    if (nearest > 6f || changes > 2)
                    {
                        failed +=
                            $"{vehicle.Spec.Name} on {c.grade * 100f:0}% at {bottom}: stopped {nearest:0.0} m short, {changes} gear changes, gear "
                            + $"{vehicle.Gear}, {vehicle.EngineRpm:0} rpm, {vehicle.SpeedKmh:0} km/h; ";
                    }
                }
                vehicle.Teleport(home + Vector3.up * 0.4f + (vehicle == auto ? Vector3.forward * 14f : Vector3.zero), _startRotation);
                yield return Seconds(0.5f);
            }
            _player.GetInto(_vehicle);
            Assert.IsEmpty(failed);
        }
    }
}
