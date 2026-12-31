using System.Collections;
using System.Linq;
using Idukki.Animals;
using Idukki.Player;
using Idukki.Rules.Water;
using Idukki.World;
using NUnit.Framework;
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
            Vector3 place = default;
            bool ok = false;
            Vector4[] all = WaterMap.All.Where(m => m.name == "Lakes").SelectMany(m => m.Points).ToArray();
            if (all.Length == 0)
            {
                yield return SetDown(RiverBridge());
                all = WaterMap
                    .All.SelectMany(m => m.Points)
                    .Where(p => p.w > 9f && WaterMap.Find(new Vector3(p.x, p.y, p.z), out Water q) && q.Flow.magnitude < 1.1f)
                    .ToArray();
            }
            Assert.IsNotEmpty(all, "deep, quiet water");
            int step = 1;
            int exist = 0;
            int ground = 0;
            float deepest = 0f;
            foreach (
                Vector4 p in all.OrderBy(q => (new Vector2(q.x, q.z) - new Vector2(_startPosition.x, _startPosition.z)).sqrMagnitude)
                    .Where((q, i) => i % step == 0)
            )
            {
                var at = new Vector3(p.x, p.y, p.z);
                if (
                    Object
                        .FindObjectsByType<WorldPlace>()
                        .Any(d => d.DisplayName.EndsWith("Dam", StringComparison.Ordinal) && (d.transform.position - at).magnitude < 110f)
                )
                {
                    continue;
                }

                if (!WorldStreamer.Instance.Exists(at))
                {
                    continue;
                }

                exist++;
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
                ground++;
                deepest = Mathf.Max(deepest, p.y - bed);
                if (p.y - bed < least || p.y - bed > most)
                {
                    continue;
                }

                place = at;
                ok = true;
                break;
            }
            Assert.IsTrue(
                ok,
                $"deep water in a lake of the imported world ({all.Length} points, {exist} in built squares, {ground} over ground, {deepest:0.0} m the deepest)"
            );
            found(place);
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
            Vector3 there = default;
            for (int k = 0; k < 16; k++)
            {
                Vector3 p = lake + Quaternion.Euler(0f, k * 22.5f, 0f) * Vector3.forward * 16f;
                if (WaterMap.Find(p, out Water w) && w.Surface - Ground.Height(new Vector3(p.x, w.Surface, p.z), w.Surface) > 1.5f)
                {
                    there = p;
                    break;
                }
            }
            Assert.AreNotEqual(Vector3.zero, there, "water for it");
            there.y = lake.y - 0.245f;
            Crocodile it = Object.FindAnyObjectByType<WaterLife>().Put(there, 0f, CrocodileMood.Drifting);
            yield return Seconds(1f);
            Assert.That(lake.y - it.transform.position.y, Is.InRange(0.15f, 1.2f), "it floats with its back out");
            yield return ShowMe(
                "crocodile",
                it.transform.position + new Vector3(2.6f, 1.3f, 2.2f),
                it.transform.position + Vector3.up * 0.15f
            );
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
            // Out of the water it does not follow him.
            GameObject dock = Platform(him.transform.position + new Vector3(0f, 2.2f, 0f), new Vector3(5f, 0.5f, 5f));
            _health.Set(PlayerHealth.Max);
            him.Teleport(dock.transform.position + Vector3.up * 0.4f, 0f);
            int bites = it.Bites;
            yield return Seconds(20f);
            Assert.AreEqual(bites, it.Bites, "a man out of the water is left alone");
            Object.Destroy(it.gameObject);
            Object.Destroy(dock);
            WaterLife.On = true;
            him.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
            yield return Seconds(1f);
        }

        // A picture for the eye, taken by a camera of its own: Builds/Previews/look_<name>.png.
        static IEnumerator ShowMe(string name, Vector3 from, Vector3 to)
        {
            yield return null;
            var eye = new GameObject("Eye").AddComponent<Camera>();
            eye.CopyFrom(Camera.main);
            eye.cullingMask = ~0;
            eye.clearFlags = CameraClearFlags.Skybox;
            eye.fieldOfView = 55f;
            eye.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
            eye.enabled = false;
            var lens = Camera.main.GetComponent<Idukki.Rendering.UnderwaterView>();
            if (lens)
            {
                var own = eye.gameObject.AddComponent<Idukki.Rendering.UnderwaterView>();
                own.CopyFrom(lens);
                own.Look(WaterMap.Find(from, out Water w) ? w.Surface : float.NegativeInfinity);
            }
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            eye.targetTexture = rt;
            // Nobody is in the picture of the game's own camera here, and who is not seen is not animated: for this picture everybody near is. It is taken when
            // everything has been put in its place for the frame.
            Animator[] near = Object.FindObjectsByType<Animator>().Where(a => (a.transform.position - to).sqrMagnitude < 900f).ToArray();
            AnimatorCullingMode[] was = near.Select(a => a.cullingMode).ToArray();
            foreach (Animator a in near)
            {
                a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }

            yield return null;
            yield return null;
            var last = eye.gameObject.AddComponent<LastOfAll>();
            last.Do = () =>
            {
                eye.Render();
                eye.Render();
            };
            while (last.Do != null)
            {
                yield return null;
            }

            for (int i = 0; i < near.Length; i++)
            {
                if (near[i])
                {
                    near[i].cullingMode = was[i];
                }
            }

            RenderTexture.active = rt;
            var t = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            RenderTexture.active = null;
            string dir = System.IO.Path.Combine(Application.dataPath, "../../Builds/Previews");
            System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "look_" + name + ".png"), t.EncodeToPNG());
            eye.targetTexture = null;
            Object.Destroy(rt);
            Object.Destroy(t);
            Object.Destroy(eye.gameObject);
        }
    }

    /// <summary>Does something once at the very end of a frame's LateUpdate.</summary>
    [DefaultExecutionOrder(32000)]
    public sealed class LastOfAll : MonoBehaviour
    {
        public System.Action Do;

        void LateUpdate()
        {
            Do?.Invoke();
            Do = null;
        }
    }
}
