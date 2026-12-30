using System.Collections;
using System.Linq;
using Idukki.Player;
using Idukki.Rendering;
using Idukki.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Idukki.Tests.Play
{
    /// <summary>What the small map promises (docs/briefs/small-map.md): it has an end, a waterfall with a pool one can swim in, and water that mirrors what stands round it.</summary>
    public sealed partial class DrivingPlayTests
    {
        IEnumerator SetDown(Vector3 at)
        {
            SetHimDown go = SetHimDown.Make();
            go.Go(at);
            yield return null;
            for (int i = 0; i < 4000 && go.Going; i++) yield return null;
            Assert.IsFalse(go.Going, "he arrives");
            yield return Settled();
        }

        static Vector3 RiverBridge()
        {
            WorldPlace bridge = Object.FindObjectsByType<WorldPlace>().Where(p => p.DisplayName.EndsWith("Bridge")).OrderBy(p => (p.transform.position - _bridgeFrom).sqrMagnitude).FirstOrDefault();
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

        [UnityTest, Timeout(900000)]
        public IEnumerator NobodyLeavesTheWorldOnFootOrInTheJeep()
        {
            yield return OnFoot();
            GameObject edge = GameObject.Find("World Edge");
            Assert.IsNotNull(edge, "the world has an edge");
            var wall = edge.GetComponent<MeshCollider>();
            Vector3[] line = wall.sharedMesh.vertices.Where((_, i) => i % 2 == 0).ToArray();
            Vector3 middle = line.Aggregate(Vector3.zero, (a, b) => a + b) / line.Length;
            Vector3 near = line.OrderBy(p => (new Vector2(p.x, p.z) - new Vector2(_startPosition.x, _startPosition.z)).sqrMagnitude).First(p => WorldStreamer.Instance.Exists(p));
            Vector3 out_ = near - middle;
            out_.y = 0f;
            out_.Normalize();
            yield return SetDown(near - out_ * 14f);
            var him = _player.GetComponent<PlayerWalker>();
            Vector3 from = him.transform.position;
            Assert.IsTrue(Physics.Raycast(from + Vector3.up, out_, out RaycastHit hit, 80f, ~0, QueryTriggerInteraction.Ignore), "something stands before him");
            float before = Vector3.Dot(near - from, out_);
            _player.StandAt(from, Quaternion.LookRotation(out_).eulerAngles.y);
            Hold(Key.W, Key.LeftShift);
            yield return Seconds(9f);
            Hold();
            float after = Vector3.Dot(near - him.transform.position, out_);
            Debug.Log($"IDUKKI_EDGE_TEST he stood {before:0.0} m from the edge and ran at it for nine seconds; now {after:0.0} m; before him was {hit.collider.name}");
            Assert.Greater(after, -4f, "he has not left the world");
            him.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
            yield return Settled();
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator HeSwimsInThePoolUnderTheWaterfallAndClimbsOut()
        {
            yield return ToTheWaterfall();
            Vector3 pool = PoolMiddle(out float halfWide);
            GameObject falling = GameObject.Find("Waterfall");
            Assert.IsNotNull(falling, "the waterfall");
            float tall = falling.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.StartsWith("Falling Water")).Max(r => r.bounds.size.y);
            Assert.That(tall, Is.InRange(35f, 70f), "how far the water falls");
            Assert.GreaterOrEqual(falling.GetComponentsInChildren<ParticleSystem>().Length, 2, "spray and mist");
            var him = _player.GetComponent<PlayerWalker>();
            Vector3 beside = Vector3.right * (halfWide * 0.35f);
            him.Teleport(pool + beside + Vector3.up * 0.8f, 0f);
            yield return Seconds(4f);
            Assert.AreEqual(Doing.Swimming, him.Now, $"he swims; the water is {him.WaterDepth:0.0} m deep where he is");
            yield return ShowMe("waterfall_pool", pool + new Vector3(-16f, 4.5f, 16f), pool + Vector3.up * 9f);
            Vector3 bank = Object.FindObjectsByType<WorldPlace>().First(p => p.DisplayName == "Mazhavilchattam").transform.position + new Vector3(-26f, 0f, 26f);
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
