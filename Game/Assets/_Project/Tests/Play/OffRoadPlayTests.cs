using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using OpenWorld.Vehicles;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Idukki.Tests.Play
{
    public sealed partial class DrivingPlayTests
    {
        /// <summary>A careful driver on the off-road track, with the keys anybody has: where he is along it, how long he has not got on, what the way did to
        /// the jeep.</summary>
        sealed class TrackDriver
        {
            public const int TooLong = 50 * 14; // pictures without getting on

            readonly Rigidbody _body = _jeep.GetComponent<Rigidbody>();
            int _furthest;
            float _sum;
            int _rough;

            public TrackDriver(List<Vector3> line, int at)
            {
                Line = line;
                At = at;
                _furthest = at;
            }

            public List<Vector3> Line { get; set; }
            public int At { get; private set; }
            public int Still { get; private set; }
            public int Frames { get; private set; }
            public float Slowest { get; private set; } = 1f;
            public float Lean { get; private set; }
            public float Rough => _rough / (float)Frames;
            public float Speed => _sum / Frames;

            public float Turn
            {
                get
                {
                    Vector3 to = _jeep.transform.InverseTransformPoint(Line[Mathf.Min(Line.Count - 1, At + 11)]);
                    return Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                }
            }

            /// <summary>What he presses now: towards a point a few metres on, between 9 and 15 km/h.</summary>
            public Key[] Keys()
            {
                Vector3 p = _jeep.transform.position;
                for (int i = At; i < Mathf.Min(Line.Count, At + 14); i++)
                {
                    At = (Line[i] - p).sqrMagnitude < (Line[At] - p).sqrMagnitude ? i : At;
                }

                float turn = Turn;
                float forward = Vector3.Dot(_body.linearVelocity, _jeep.transform.forward) * 3.6f;
                var keys = new List<Key>();
                if (forward is < 9f or > 15f)
                {
                    keys.Add(forward < 9f ? Key.W : Key.S);
                }

                if (turn > 3f && _jeep.SteerAngle < turn)
                {
                    keys.Add(Key.D);
                }
                else if (turn < -3f && _jeep.SteerAngle > turn)
                {
                    keys.Add(Key.A);
                }

                return keys.ToArray();
            }

            /// <summary>After the picture: how it went.</summary>
            public void Note()
            {
                Frames++;
                Slowest = Mathf.Min(Slowest, _jeep.Grip);
                Lean = Mathf.Max(Lean, Vector3.Angle(_jeep.transform.up, Vector3.up));
                _rough += _jeep.Shake > 0.15f ? 1 : 0;
                _sum += _jeep.SpeedKmh;
                Still = At > _furthest ? 0 : Still + 1;
                _furthest = Mathf.Max(_furthest, At);
            }
        }

        /// <summary>A careful driver takes the jeep over the whole off-road track with the keys anybody has. It must be hard going and it must be
        /// possible.</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator TheJeepCanBeDrivenOverTheWholeOffRoadTrack()
        {
            yield return ToTheTrack();
            var he = new TrackDriver(TrackSoFar(out bool whole), 14);
            Assert.Greater(he.Line.Count, 200, "the track is in the world");
            _jeep.Teleport(he.Line[14] + Vector3.up * 0.9f, Quaternion.LookRotation(he.Line[20] - he.Line[14]));
            yield return Seconds(2f);
            Assert.IsTrue(_jeep.EngineRunning);
            while (he.Frames < 50 * 900 && (he.At < he.Line.Count - 16 || !whole))
            {
                if (!whole && he.Frames % 25 == 0)
                {
                    he.Line = TrackSoFar(out whole); // the next piece comes with its square, as he drives
                }

                Vector3 p = _jeep.transform.position;
                Hold(he.Keys());
                yield return Frame();
                he.Note();
                Assert.Greater(_jeep.transform.up.y, 0.35f, $"turned over at {p}, {he.At * 0.5f:0} m along");
                yield return NotStuck(he);
                if (he.At == he.Line.Count / 5 && he.Still == 0)
                {
                    Transform j = _jeep.transform;
                    yield return ShowMe("track_jeep", p - j.forward * 7f + j.right * 3f + Vector3.up * 2.6f, p + Vector3.up * 0.6f);
                }
            }

            yield return StandStill();
            Debug.Log(
                $"IDUKKI_TRACK_DRIVEN {he.At * 0.5f:0} m in {he.Frames / 50f:0} s, {he.Speed:0.0} km/h, least grip {he.Slowest:0.00}, most "
                    + $"lean {he.Lean:0} degrees, rough {100f * he.Rough:0}% of the time"
            );
            Assert.IsTrue(whole, "the track leads to Kattumadam");
            Assert.GreaterOrEqual(he.At, he.Line.Count - 16, "to the end of it");
            Assert.Less(he.Slowest, 0.75f, "slippery in places");
            Assert.Greater(he.Lean, 14f, "it tips him about");
            Assert.Greater(he.Rough, 1f / 40f, "and shakes him");
            Assert.IsFalse(_health.IsDown);
        }

        static IEnumerator NotStuck(TrackDriver he)
        {
            if (he.Still <= TrackDriver.TooLong)
            {
                yield break;
            }

            Vector3 p = _jeep.transform.position;
            yield return ShowMe("track_stuck", p + _jeep.transform.right * 5f + Vector3.up * 2.5f, p);
            float aside = (he.Line[he.At] - p).magnitude;
            Assert.Fail($"stuck at {p}, {he.At * 0.5f:0} m along, {aside:0.0} m off the line, turn {he.Turn:0} ({Standing()})");
        }

        IEnumerator StandStill()
        {
            Hold(Key.Space);
            yield return Seconds(1f);
            Hold();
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
                var he = new TrackDriver(line, begin);
                int end = Mathf.Min(line.Count - 16, begin + 245);
                while (he.At < end && he.Still < TrackDriver.TooLong)
                {
                    Hold(he.Keys());
                    yield return Frame();
                    he.Note();
                }

                line = TrackSoFar(out _);
                if (he.At < end)
                {
                    Vector3 p = _jeep.transform.position;
                    held += $" {he.At * 0.5f:0} m at {p}, started {off:0.0} m beside the line at {begin * 0.5f:0} m ({Standing()});";
                    yield return ShowMe($"track_held_{he.At / 2}", p + _jeep.transform.right * 5f + Vector3.up * 2.5f, p);
                }
            }

            yield return StandStill();
            Assert.IsEmpty(held, "the jeep was held:" + held);
        }
    }
}
