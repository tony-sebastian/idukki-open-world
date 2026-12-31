using System.Collections;
using System.Collections.Generic;
using Idukki.Vehicles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Idukki.Tests.Play
{
    public sealed partial class DrivingPlayTests
    {
        /// <summary>A careful driver takes the jeep over the whole off-road track with the keys anybody has. It must be hard going and it must be
        /// possible.</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator TheJeepCanBeDrivenOverTheWholeOffRoadTrack()
        {
            yield return ToTheTrack();
            List<Vector3> line = TrackSoFar(out bool whole);
            Assert.Greater(line.Count, 200, "the track is in the world");
            Rigidbody body = _jeep.GetComponent<Rigidbody>();
            _jeep.Teleport(line[14] + Vector3.up * 0.9f, Quaternion.LookRotation(line[20] - line[14]));
            yield return Seconds(2f);
            int at = 14;
            int furthest = 14;
            int still = 0;
            float slowest = 1f;
            float shaken = 0f;
            float lean = 0f;
            float sum = 0f;
            int frames = 0;
            int rough = 0;
            Assert.IsTrue(_jeep.EngineRunning);
            for (; frames < 50 * 900 && (at < line.Count - 16 || !whole); frames++)
            {
                if (!whole && frames % 25 == 0)
                {
                    line = TrackSoFar(out whole); // the next piece comes with its square, as he drives
                }

                Vector3 p = _jeep.transform.position;
                for (int i = at; i < Mathf.Min(line.Count, at + 14); i++)
                {
                    if ((line[i] - p).sqrMagnitude < (line[at] - p).sqrMagnitude)
                    {
                        at = i;
                    }
                }

                Vector3 to = _jeep.transform.InverseTransformPoint(line[Mathf.Min(line.Count - 1, at + 11)]);
                float turn = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                float forward = Vector3.Dot(body.linearVelocity, _jeep.transform.forward) * 3.6f;
                var keys = new List<Key>();
                if (forward < 9f)
                {
                    keys.Add(Key.W);
                }
                else if (forward > 15f)
                {
                    keys.Add(Key.S);
                }

                if (turn > 3f && _jeep.SteerAngle < turn)
                {
                    keys.Add(Key.D);
                }
                else if (turn < -3f && _jeep.SteerAngle > turn)
                {
                    keys.Add(Key.A);
                }

                Hold(keys.ToArray());
                yield return Frame();
                slowest = Mathf.Min(slowest, _jeep.Grip);
                shaken = Mathf.Max(shaken, _jeep.Shake);
                lean = Mathf.Max(lean, Vector3.Angle(_jeep.transform.up, Vector3.up));
                if (_jeep.Shake > 0.15f)
                {
                    rough++;
                }

                sum += _jeep.SpeedKmh;
                if (at > furthest)
                {
                    furthest = at;
                    still = 0;
                }
                else
                {
                    still++;
                }

                Assert.Greater(_jeep.transform.up.y, 0.35f, $"turned over at {p}, {at * 0.5f:0} m along");
                if (still > 50 * 14)
                {
                    yield return ShowMe("track_stuck", p + _jeep.transform.right * 5f + Vector3.up * 2.5f, p);
                    Assert.Fail(
                        $"stuck at {p}, {at * 0.5f:0} m along: gear {_jeep.Gear}, {_jeep.SpeedKmh:0.0} km/h, slope "
                            + $"{Mathf.Asin(_jeep.transform.forward.y) * Mathf.Rad2Deg:0} degrees, grip {_jeep.Grip:0.00}, off the line by "
                            + $"{(line[at] - p).magnitude:0.0} m, turn {turn:0}"
                    );
                }
                if (at == line.Count / 5 && still == 0)
                {
                    yield return ShowMe(
                        "track_jeep",
                        p - _jeep.transform.forward * 7f + _jeep.transform.right * 3f + Vector3.up * 2.6f,
                        p + Vector3.up * 0.6f
                    );
                }
            }
            Hold(Key.Space);
            yield return Seconds(1f);
            Hold();
            Debug.Log(
                $"IDUKKI_TRACK_DRIVEN {at * 0.5f:0} m in {frames / 50f:0} s, {sum / frames:0.0} km/h, least grip {slowest:0.00}, most "
                    + $"lean {lean:0} degrees, rough {100f * rough / frames:0}% of the time"
            );
            Assert.IsTrue(whole, "the track leads to Kattumadam");
            Assert.GreaterOrEqual(at, line.Count - 16, "to the end of it");
            Assert.Less(slowest, 0.75f, "slippery in places");
            Assert.Greater(lean, 14f, "it tips him about");
            Assert.Greater(rough, frames / 40, "and shakes him");
            Assert.IsFalse(_health.IsDown);
        }

        /// <summary>What the jeep says of itself where it stands, so that a hold is understood from the report alone.</summary>
        static string Standing() =>
            $"{_jeep.SpeedKmh:0.0} km/h, gear {_jeep.Gear}, {_jeep.EngineRpm:0} rpm, engine "
            + $"{(_jeep.EngineRunning ? "running" : "not running")}, power left {_jeep.PowerLeft:0.00}, "
            + $"wheels spin {_jeep.Slip:0.00}, grip {_jeep.Grip:0.00}, low range {_jeep.LowRangeTaken:0.00}, climb help "
            + $"{_jeep.ClimbHelp:0.00}, all wheels on the ground {_jeep.AllWheelsGrounded}, "
            + $"nose up {Mathf.Asin(Mathf.Clamp(_jeep.transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg:0} degrees, leaning "
            + $"{Vector3.Angle(_jeep.transform.up, Vector3.up):0} degrees, vehicle's health "
            + $"{(_jeep.TryGetComponent(out VehicleDamage hurt) ? hurt.Health : -1f):0.00}";

        /// <summary>
        /// Nobody drives exactly on the line. Every part of the track is driven from beside it too, now left, now right: no hole or lip may hold the jeep for
        /// good.
        /// (A mud hole at 935 m once let it through from the middle and held it from half a metre beside.)
        /// </summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator NothingOnTheOffRoadTrackHoldsTheJeepForGood()
        {
            yield return ToTheTrack();
            List<Vector3> line = TrackSoFar(out _);
            Rigidbody body = _jeep.GetComponent<Rigidbody>();
            float off = 0.5f;
            string held = "";
            Assert.Greater(line.Count, 200, "the track is in the world");
            for (int begin = 20; begin < line.Count - 60; begin += 230)
            {
                off = -off;
                Vector3 way = (line[begin + 6] - line[begin]).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, way);
                Hold();
                _jeep.Teleport(line[begin] + side * off + Vector3.up * 0.9f, Quaternion.LookRotation(way));
                yield return Seconds(2f);
                int at = begin;
                int best = begin;
                int still = 0;
                int end = Mathf.Min(line.Count - 16, begin + 245);
                while (at < end && still < 50 * 14)
                {
                    Vector3 p = _jeep.transform.position;
                    for (int i = at; i < Mathf.Min(line.Count, at + 14); i++)
                    {
                        if ((line[i] - p).sqrMagnitude < (line[at] - p).sqrMagnitude)
                        {
                            at = i;
                        }
                    }

                    Vector3 to = _jeep.transform.InverseTransformPoint(line[Mathf.Min(line.Count - 1, at + 11)]);
                    float turn = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                    float forward = Vector3.Dot(body.linearVelocity, _jeep.transform.forward) * 3.6f;
                    var keys = new List<Key>();
                    if (forward < 9f)
                    {
                        keys.Add(Key.W);
                    }
                    else if (forward > 15f)
                    {
                        keys.Add(Key.S);
                    }

                    if (turn > 3f && _jeep.SteerAngle < turn)
                    {
                        keys.Add(Key.D);
                    }
                    else if (turn < -3f && _jeep.SteerAngle > turn)
                    {
                        keys.Add(Key.A);
                    }

                    Hold(keys.ToArray());
                    yield return Frame();
                    if (at > best)
                    {
                        best = at;
                        still = 0;
                    }
                    else
                    {
                        still++;
                    }
                }
                line = TrackSoFar(out _);
                if (at < end)
                {
                    Vector3 p = _jeep.transform.position;
                    held += $" {at * 0.5f:0} m at {p}, started {off:0.0} m beside the line at {begin * 0.5f:0} m ({Standing()});";
                    yield return ShowMe($"track_held_{at / 2}", p + _jeep.transform.right * 5f + Vector3.up * 2.5f, p);
                }
            }
            Hold(Key.Space);
            yield return Seconds(1f);
            Hold();
            Assert.IsEmpty(held, "the jeep was held:" + held);
        }
    }
}
