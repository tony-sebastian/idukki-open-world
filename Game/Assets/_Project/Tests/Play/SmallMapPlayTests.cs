using System.Collections;
using System.Globalization;
using System.Linq;
using Idukki.Player;
using Idukki.Rendering;
using Idukki.Rules.OnFoot;
using Idukki.Rules.Water;
using Idukki.UI;
using Idukki.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using StringComparison = System.StringComparison;

namespace Idukki.Tests.Play
{
    /// <summary>What the small map promises (docs/briefs/small-map.md): it has an end, a waterfall with a pool one can swim in, and water that mirrors what
    /// stands round it.</summary>
    public sealed partial class DrivingPlayTests
    {
        static IEnumerator SetDown(Vector3 at)
        {
            MapTravel go = MapTravel.Make();
            go.Go(at);
            yield return null;
            for (int i = 0; i < 4000 && go.Going; i++)
            {
                yield return null;
            }

            Assert.IsFalse(go.Going, "he arrives");
            yield return Settled();
        }

        static Vector3 RiverBridge()
        {
            WorldPlace bridge = Object
                .FindObjectsByType<WorldPlace>()
                .Where(p => p.DisplayName.EndsWith("Bridge", StringComparison.Ordinal))
                .OrderBy(p => (p.transform.position - _bridgeFrom).sqrMagnitude)
                .FirstOrDefault();
            Assert.IsNotNull(bridge, "a bridge over the river is on the map");
            return bridge.transform.position;
        }

        static readonly Vector3 _bridgeFrom = Vector3.zero;

        static Vector3 PoolMiddle(out float halfWide)
        {
            WaterMap pool = WaterMap.All.FirstOrDefault(m => m.name == "Pool");
            Assert.IsNotNull(pool, "the pool under the waterfall");
            Vector4 p = pool.Points[0];
            halfWide = p.w;
            return new Vector3(p.x, p.y, p.z);
        }

        IEnumerator ToTheWaterfall()
        {
            yield return OnFoot();
            WorldPlace falls = Object.FindObjectsByType<WorldPlace>().FirstOrDefault(p => p.DisplayName == "Mazhavilchattam");
            Assert.IsNotNull(falls, "the waterfall is on the map");
            yield return SetDown(falls.transform.position + new Vector3(-26f, 0f, 26f));
        }

        /// <summary>The jeep, with him in it, is set down where the off-road track leaves the road; its squares are in the world after that.</summary>
        IEnumerator ToTheTrack()
        {
            if (_player.Current != PlayerSession.Mode.Driving || _player.Vehicle != _jeep)
            {
                _player.GetInto(_jeep);
            }

            _vehicle = _jeep;
            MapNames.Entry start = Object.FindAnyObjectByType<MapNames>().Entries.First(e => e.Name == "Off-road track");
            yield return SetDown(new Vector3(start.At.x, _startPosition.y, start.At.y));
        }

        readonly System.Collections.Generic.SortedDictionary<int, Vector3[]> _pieces = new();

        /// <summary>The line of the track as far as it is known: pieces come into the world with the squares they lie on, and one that has been seen is
        /// kept.</summary>
        System.Collections.Generic.List<Vector3> TrackSoFar(out bool whole)
        {
            foreach (TrailSurface t in Object.FindObjectsByType<TrailSurface>())
            {
                int number = int.Parse(t.name.Substring(6), CultureInfo.InvariantCulture);
                if (!_pieces.ContainsKey(number))
                {
                    _pieces[number] = Enumerable.Range(0, t.Count).Select(t.Point).ToArray();
                }
            }

            var line = new System.Collections.Generic.List<Vector3>();
            foreach (Vector3[] piece in _pieces.Where((p, i) => p.Key == _pieces.Keys.First() + i).Select(p => p.Value))
            {
                line.AddRange(line.Count == 0 ? piece : piece.Skip(1));
            }

            WorldPlace top = Object.FindObjectsByType<WorldPlace>().FirstOrDefault(p => p.DisplayName == "Kattumadam");
            whole = top && line.Count > 0 && (line[^1] - top.transform.position).magnitude < 90f;
            return line;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator AWheelRollsOffTheTarAndOnAgainWithoutAStep()
        {
            yield return OnFoot();
            Physics.SyncTransforms();
            Vector3 me = Object.FindAnyObjectByType<PlayerBody>().transform.position;
            int edges = 0;
            int feet = 0;
            foreach (RoadSamples road in Object.FindObjectsByType<RoadSamples>())
            {
                Vector3[] line = road.Points;
                for (int i = 1; i + 1 < line.Length; i += 3)
                {
                    Vector3 along = line[i + 1] - line[i - 1];
                    if ((line[i] - me).magnitude > 260f || along.magnitude > 40f || along.magnitude < 0.5f)
                    {
                        continue;
                    }

                    Vector3 across = new Vector3(-along.z, 0f, along.x).normalized;
                    foreach (float side in new[] { -1f, 1f })
                    {
                        string was = null;
                        float high = 0f;
                        for (float out_ = 2f; out_ < 6f; out_ += 0.05f)
                        {
                            Vector3 from = line[i] + across * (side * out_) + Vector3.up * 1.2f;
                            if (!Physics.Raycast(from, Vector3.down, out RaycastHit hit, 4f, ~0, QueryTriggerInteraction.Ignore))
                            {
                                break;
                            }

                            string now =
                                hit.collider is TerrainCollider ? "ground"
                                : hit.collider.name.StartsWith("Shoulder", StringComparison.Ordinal) ? "shoulder"
                                : hit.collider.transform.parent && hit.collider.transform.parent.name == "Roads" ? "tar"
                                : "other";
                            if (now == "other")
                            {
                                break;
                            }

                            bool onOff = was != null && now != was && (now == "shoulder" || was == "shoulder");
                            if (onOff)
                            {
                                Assert.Less(Mathf.Abs(hit.point.y - high), 0.10f, $"from {was} to {now} at {hit.point}");
                            }

                            if (onOff && was == "tar")
                            {
                                edges++;
                            }

                            if (onOff && now == "ground")
                            {
                                feet++;
                            }

                            was = now;
                            high = hit.point.y;
                        }
                    }
                }
            }
            Assert.Greater(edges, 20, "the tar's edge leads to a shoulder");
            Assert.Greater(feet, 15, "the shoulder ends on the ground");
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator NobodyLeavesTheWorldOnFootOrInTheJeep()
        {
            yield return OnFoot();
            GameObject edge = GameObject.Find("World Edge");
            Assert.IsNotNull(edge, "the world has an edge");
            var wall = edge.GetComponent<MeshCollider>();
            Vector3[] line = wall.sharedMesh.vertices.Where((_, i) => i % 2 == 0).ToArray();
            Vector3 middle = line.Aggregate(Vector3.zero, (a, b) => a + b) / line.Length;
            Vector3 near = line.OrderBy(p => (new Vector2(p.x, p.z) - new Vector2(_startPosition.x, _startPosition.z)).sqrMagnitude)
                .First(p => WorldStreamer.Instance.Exists(p));
            Vector3 out_ = near - middle;
            out_.y = 0f;
            out_.Normalize();
            yield return SetDown(near - out_ * 14f);
            var him = _player.GetComponent<PlayerWalker>();
            Vector3 from = him.transform.position;
            Assert.IsTrue(
                Physics.Raycast(from + Vector3.up, out_, out RaycastHit hit, 80f, ~0, QueryTriggerInteraction.Ignore),
                "something stands before him"
            );
            float before = Vector3.Dot(near - from, out_);
            _player.StandAt(from, Quaternion.LookRotation(out_).eulerAngles.y);
            Hold(Key.W, Key.LeftShift);
            yield return Seconds(9f);
            Hold();
            float after = Vector3.Dot(near - him.transform.position, out_);
            Debug.Log(
                $"IDUKKI_EDGE_TEST he stood {before:0.0} m from the edge and ran at it for nine seconds; now {after:0.0} m; before him was {hit.collider.name}"
            );
            Assert.Greater(after, -4f, "he has not left the world");
            him.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
            yield return Settled();
        }

        /// <summary>From the middle of the river at the bridge: the side on which the bank is reached first, and where dry ground begins there.</summary>
        static Vector3 RiverBank(Vector3 bridge, out Vector3 into)
        {
            Vector4[] river = WaterMap
                .All.SelectMany(m => m.Points)
                .Where(p => p.w > 14f && Vector3.Distance(p, bridge) < 200f)
                .OrderBy(p => Mathf.Abs(Vector3.Distance(p, bridge) - 60f))
                .ToArray();
            Assert.IsNotEmpty(river, "a river at the bridge, at least 28 m from bank to bank");
            Vector3 middle = river[0];
            Vector3 next = river.Skip(1).OrderBy(p => Vector3.Distance(p, middle)).First();
            Vector3 along = Vector3.ProjectOnPlane(next - middle, Vector3.up).normalized;
            into = -Vector3.Cross(Vector3.up, along);
            for (float off = 0f; off < 60f; off += 0.25f)
            {
                Vector3 at = middle - into * off;
                at.y = Ground.Height(at, middle.y);
                if (at.y > middle.y + 0.15f)
                {
                    return at;
                }
            }

            Assert.Fail("no bank within sixty metres of the middle of the river");
            return middle;
        }

        // The owner's find of 2026-12-31: the river was too narrow and too shallow to swim in, and he never dived (docs/PROBLEMS.md P-0075).
        [UnityTest, Timeout(900000)]
        public IEnumerator FromTheBankOfTheRiverHeJumpsInHeadFirstSwimsAndTreadsWater()
        {
            yield return OnFoot();
            Vector3 bridge = RiverBridge();
            yield return SetDown(bridge);
            Vector3 bank = RiverBank(bridge, out Vector3 into);
            Vector3 back = bank - into * 4f;
            back.y = Ground.Height(back, bank.y) + 0.2f;
            _player.StandAt(back, Quaternion.LookRotation(into).eulerAngles.y);
            yield return Seconds(1f);
            var him = _player.GetComponent<PlayerWalker>();
            Animator body = Object.FindAnyObjectByType<PlayerBody>().GetComponent<Animator>();
            bool dived = false;
            for (int i = 0; i < 400 && !dived; i++)
            {
                bool atTheEdge = Vector3.Dot(him.transform.position - bank, into) > -0.4f;
                Hold(atTheEdge ? new[] { Key.W, Key.Space } : new[] { Key.W });
                yield return Frame();
                dived = body.GetCurrentAnimatorStateInfo(0).IsName(HeadFirst.Movement);
                if (dived)
                {
                    yield return ShowMe(
                        "river_dive",
                        him.transform.position + Vector3.Cross(Vector3.up, into) * 6f + Vector3.up * 1.5f,
                        him.transform.position + Vector3.up
                    );
                }
            }

            Assert.IsTrue(dived, $"he goes in head first; he is {him.Now} at {him.transform.position}, the bank at {bank}");
            Hold(Key.W);
            yield return Seconds(5f);
            Assert.AreEqual(Doing.Swimming, him.Now, $"he swims; the water is {him.WaterDepth:0.0} m deep where he is");
            yield return ShowMe("river_swim", him.transform.position - into * 9f + Vector3.up * 4f, him.transform.position);
            Hold();
            yield return Seconds(4f);
            Assert.AreEqual(Doing.Swimming, him.Now, "with nothing pressed he treads water: he cannot stand here");
            Assert.That(him.WaterDepth, Is.InRange(1.2f, 1.6f), "head out of the water");
            yield return ShowMe("river_tread", him.transform.position - into * 5f + Vector3.up * 2f, him.transform.position);
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator HeSwimsInThePoolUnderTheWaterfallAndClimbsOut()
        {
            yield return ToTheWaterfall();
            Vector3 pool = PoolMiddle(out float halfWide);
            GameObject falling = GameObject.Find("Waterfall");
            Assert.IsNotNull(falling, "the waterfall");
            float tall = falling
                .GetComponentsInChildren<MeshRenderer>()
                .Where(r => r.name.StartsWith("Falling Water", StringComparison.Ordinal))
                .Max(r => r.bounds.size.y);
            Assert.That(tall, Is.InRange(35f, 70f), "how far the water falls");
            Assert.GreaterOrEqual(falling.GetComponentsInChildren<ParticleSystem>().Length, 2, "spray and mist");
            var him = _player.GetComponent<PlayerWalker>();
            Vector3 beside = Vector3.right * (halfWide * 0.35f);
            him.Teleport(pool + beside + Vector3.up * 0.8f, 0f);
            yield return Seconds(4f);
            Assert.AreEqual(Doing.Swimming, him.Now, $"he swims; the water is {him.WaterDepth:0.0} m deep where he is");
            yield return ShowMe("waterfall_pool", pool + new Vector3(-16f, 4.5f, 16f), pool + Vector3.up * 9f);
            Vector3 bank =
                Object.FindObjectsByType<WorldPlace>().First(p => p.DisplayName == "Mazhavilchattam").transform.position
                + new Vector3(-26f, 0f, 26f);
            Vector3 way = bank - him.transform.position;
            way.y = 0f;
            _player.StandAt(him.transform.position, Quaternion.LookRotation(way).eulerAngles.y);
            bool ashore = false;
            for (int i = 0; i < 60 && !ashore; i++)
            {
                Hold(i % 4 == 3 ? new[] { Key.W, Key.Space } : new[] { Key.W });
                yield return Seconds(0.5f);
                ashore = him.Now == Doing.Walking && him.WaterDepth < 0.6f;
            }

            Hold();
            Assert.IsTrue(ashore, $"he gets out on the bank; he is {him.Now}, {him.WaterDepth:0.0} m deep");
            him.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
            yield return Settled();
        }

        [UnityTest]
        public IEnumerator APictureOfTheTownIsNotTooManyDraws()
        {
            var levels = QualityLevels.Instance;
            QualityLevels.Level had = levels.Current;
            levels.Choose((int)QualityLevels.Level.High);
            Camera eye = Camera.main;
            var picture = new RenderTexture(160, 90, 24);
            eye.targetTexture = picture;
            int mask = eye.cullingMask;
            eye.cullingMask = ~0; // every play test begins with a camera that sees nothing, to save time (P-0069)
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count");
            yield return Frame();
            long seen = 0; // the most of a few pictures: a processor that draws by itself takes seconds for each
            for (int i = 0; i < 4; i++)
            {
                yield return Frame();
                seen = System.Math.Max(seen, draws.LastValue);
            }

            eye.targetTexture = null;
            eye.cullingMask = mask;
            picture.Release();
            levels.Choose((int)had);
            Debug.Log("IDUKKI_DRAWS " + seen);
            Assert.Greater(seen, 50, "it was counted (a camera with cullingMask 0 sees nothing, P-0069)");
            Assert.Less(seen, 6000, "trees one at a time were 27 000 (P-0061)");
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator TheWaterMirrorsTheWorldNearHimAndNowhereElse()
        {
            yield return ToTheWaterfall();
            var mirror = Object.FindAnyObjectByType<WaterMirror>();
            Assert.IsNotNull(mirror, "the camera has the mirror");
            QualityLevels.Level had = QualityLevels.Instance.Current;
            QualityLevels.Instance.Choose((int)QualityLevels.Level.High);
            yield return Seconds(1.5f);
            Assert.Greater(mirror.Strength, 0.5f, "by the pool the water mirrors the world");
            QualityLevels.Instance.Choose((int)QualityLevels.Level.ExtraLow);
            yield return Seconds(0.5f);
            Assert.AreEqual(0f, mirror.Strength, "on the lowest level it is not drawn");
            QualityLevels.Instance.Choose((int)had);
            _player.GetComponent<PlayerWalker>().Teleport(_startPosition + Vector3.up * 0.3f, 0f);
            yield return Settled();
            yield return Seconds(0.5f);
            Assert.AreEqual(0f, mirror.Strength, "and where there is no water, it costs nothing");
        }
    }
}
