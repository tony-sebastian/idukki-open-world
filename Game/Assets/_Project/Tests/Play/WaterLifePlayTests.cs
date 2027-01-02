using System.Collections;
using System.Linq;
using Idukki.Animals;
using Idukki.Rules.Water;
using NUnit.Framework;
using OpenWorld.Player;
using OpenWorld.World;
using UnityEngine;
using UnityEngine.TestTools;
using StringComparison = System.StringComparison;

namespace Idukki.Tests.Play
{
    /// <summary>Fish and crocodiles, in the nearest deep, quiet water of the imported world: a lake, or a quiet reach of the river.</summary>
    public sealed partial class DrivingPlayTests
    {
        // Puts him over deep enough, quiet water: the world loads round him, and there is ground under the water.
        static IEnumerator AtALake(PlayerWalker him, float least, float most, System.Action<Vector3> found)
        {
            if (!WaterMap.All.Any(m => m.name == "Lakes" && m.Points.Length > 0))
            {
                yield return SetDown(RiverBridge());
            }

            Vector3[] all = QuietWater();
            Assert.IsNotEmpty(all, "deep, quiet water");
            float deepest = 0f;
            foreach (Vector3 at in all)
            {
                if (!Ground.TryHeight(at, out float bed))
                {
                    him.Teleport(at + Vector3.up * 2f, 0f);
                    yield return Frame();
                    yield return Frame();
                    if (!Ground.TryHeight(at, out bed))
                    {
                        continue;
                    }
                }

                deepest = Mathf.Max(deepest, at.y - bed);
                if (at.y - bed >= least && at.y - bed <= most)
                {
                    found(at);
                    yield break;
                }
            }

            Assert.Fail(
                $"no water {least} to {most} m deep in the imported world ({all.Length} places looked at, {deepest:0.0} m the deepest)"
            );
        }

        // In built squares and away from the dams, the nearest to the start first: the lakes, or where there is none the wide, slow reaches of the river.
        static Vector3[] QuietWater()
        {
            Vector4[] all = WaterMap.All.Where(m => m.name == "Lakes").SelectMany(m => m.Points).ToArray();
            if (all.Length == 0)
            {
                all = WaterMap
                    .All.SelectMany(m => m.Points)
                    .Where(p => p.w > 9f && WaterMap.Find(new Vector3(p.x, p.y, p.z), out Water q) && q.Flow.magnitude < 1.1f)
                    .ToArray();
            }

            Vector3[] dams = Object
                .FindObjectsByType<WorldPlace>()
                .Where(d => d.DisplayName.EndsWith("Dam", StringComparison.Ordinal))
                .Select(d => d.transform.position)
                .ToArray();
            return all.Select(p => new Vector3(p.x, p.y, p.z))
                .Where(at => WorldStreamer.Instance.Exists(at) && !dams.Any(d => (d - at).magnitude < 110f))
                .OrderBy(at => (new Vector2(at.x, at.z) - new Vector2(_startPosition.x, _startPosition.z)).sqrMagnitude)
                .ToArray();
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator FishSwimInTheReservoirAndFleeFromASwimmer()
        {
            yield return OnFoot();
            WaterLife.On = false;
            var him = _player.GetComponent<PlayerWalker>();
            Vector3 lake = default;
            yield return AtALake(him, 3f, 9f, p => lake = p);
            him.Teleport(lake, 0f);
            for (int i = 0; i < 1500 && FishSchools.Instance.Count < 20; i++)
            {
                yield return Frame();
            }

            Assert.GreaterOrEqual(FishSchools.Instance.Count, 20, "schools about him");
            yield return Seconds(4f);
            foreach (var f in FishSchools.Instance.Everyone())
            {
                Assert.Greater(f.under, 0.1f, "no fish swims in the air");
                Assert.Greater(f.over, -0.05f, "none in the bed");
            }
            Vector3 one = FishSchools.Instance.Everyone().OrderBy(f => (f.at - lake).sqrMagnitude).First().at;
            Assert.Less(FishSchools.Instance.Everyone().Average(f => f.speed), 1.2f, "at ease");
            {
                var s = FishSchools.Instance.Everyone().Where(f => (f.at - one).magnitude < 2.5f).Select(f => f.at).ToArray();
                Vector3 m = s.Aggregate(Vector3.zero, (a, b) => a + b) / s.Length;
                yield return ShowMe("fish", m + new Vector3(1.9f, 0.25f, 1.3f), m);
            }
            him.Teleport(one - Vector3.up * 0.9f + Vector3.right * 0.8f, 0f);
            float fastest = 0f;
            for (int i = 0; i < 40; i++)
            {
                yield return Frame();
                fastest = Mathf.Max(fastest, FishSchools.Instance.Everyone().Max(f => f.speed));
            }
            Assert.Greater(fastest, 1.8f, "they dart away");
            yield return ShowMe("fish_flee", one + new Vector3(2.4f, 0.1f, 1.6f), one);
            WaterLife.On = true;
            him.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
            yield return Seconds(1f);
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator ACrocodileStalksASwimmerBitesAndLetsGoAndAManOnTheBankIsSafe()
        {
            yield return OnFoot();
            WaterLife.On = false;
            var him = _player.GetComponent<PlayerWalker>();
            Vector3 lake = default;
            yield return AtALake(him, 2f, 5f, p => lake = p);
            him.Teleport(lake - Vector3.up * 1.4f, 0f);
            yield return Seconds(2f);
            _health.Set(PlayerHealth.Max);
            Vector3 there = Enumerable
                .Range(0, 16)
                .Select(k => lake + Quaternion.Euler(0f, k * 22.5f, 0f) * Vector3.forward * 16f)
                .FirstOrDefault(p =>
                    WaterMap.Find(p, out Water w) && w.Surface - Ground.Height(new Vector3(p.x, w.Surface, p.z), w.Surface) > 1.5f
                );
            Assert.AreNotEqual(Vector3.zero, there, "water for it");
            there.y = lake.y - 0.245f;
            Crocodile it = Object.FindAnyObjectByType<WaterLife>().Put(there, 0f, CrocodileMood.Drifting);
            yield return Seconds(1f);
            Vector3 at = it.transform.position;
            Assert.That(lake.y - at.y, Is.InRange(0.15f, 1.2f), "it floats with its back out");
            yield return ShowMe("crocodile", at + new Vector3(2.6f, 1.3f, 2.2f), at + Vector3.up * 0.15f);
            yield return ItStalksRushesAndBitesOnce(it, him);
            yield return OutOfTheWaterItLeavesHimAlone(it, him);
            Object.Destroy(it.gameObject);
            WaterLife.On = true;
            him.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
            yield return Seconds(1f);
        }

        IEnumerator ItStalksRushesAndBitesOnce(Crocodile it, PlayerWalker him)
        {
            bool stalked = false;
            bool rushed = false;
            float before = _health.Current;
            for (int i = 0; i < 2500 && it.Bites == 0; i++)
            {
                yield return Frame();
                stalked |= it.Now == CrocodileMood.Stalking;
                rushed |= it.Now == CrocodileMood.Rushing;
            }

            Assert.IsTrue(
                stalked,
                $"it comes after him ({it.Now} at {it.transform.position}, he {him.Now} {him.WaterDepth:0.0} m deep at "
                    + $"{him.transform.position}, {_player.Current}, health {_health.Current:0})"
            );
            Assert.IsTrue(rushed, "and rushes");
            Assert.AreEqual(1, it.Bites, "and bites");
            Assert.That(before - _health.Current, Is.InRange(25f, 45f), "a bite is bad, not the end");
            yield return Seconds(3f);
            Assert.AreEqual(1, it.Bites, "it lets go");
            Assert.Greater(Vector3.Distance(it.transform.position, him.transform.position), 3f, "and swims off");
        }

        IEnumerator OutOfTheWaterItLeavesHimAlone(Crocodile it, PlayerWalker him)
        {
            GameObject dock = Platform(him.transform.position + new Vector3(0f, 2.2f, 0f), new Vector3(5f, 0.5f, 5f));
            _health.Set(PlayerHealth.Max);
            him.Teleport(dock.transform.position + Vector3.up * 0.4f, 0f);
            int bites = it.Bites;
            yield return Seconds(20f);
            Assert.AreEqual(bites, it.Bites, "a man out of the water is left alone");
            Object.Destroy(dock);
        }
    }
}
