using System.Collections;
using System.Globalization;
using System.Linq;
using Idukki.Player;
using Idukki.Rules.OnFoot;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using StringComparison = System.StringComparison;

namespace Idukki.Tests.Play
{
    public sealed partial class DrivingPlayTests
    {
        [UnityTest]
        public IEnumerator ThePlayerJumpsClimbsAWallAndVaultsARailing()
        {
            yield return OnFoot();
            var walker = _player.GetComponent<PlayerWalker>();
            Vector3 high = _startPosition + Vector3.up * 60f;
            GameObject floor = Platform(high, new Vector3(30f, 1f, 30f));
            GameObject wall = Platform(high + new Vector3(0f, 1.5f, 4f), new Vector3(4f, 1.5f, 3f));
            GameObject rail = Platform(high + new Vector3(8f, 0.95f, 4f), new Vector3(4f, 0.95f, 0.24f));
            walker.Teleport(high + Vector3.up * 0.1f, 0f);
            yield return Seconds(0.5f);
            float ground = _player.transform.position.y;
            float top = ground;
            Press(Key.Space);
            for (int i = 0; i < 45; i++)
            {
                yield return Frame();
                top = Mathf.Max(top, _player.transform.position.y);
            }
            Assert.That(top - ground, Is.InRange(0.3f, 0.6f), "a standing jump, in metres");
            Hold();
            Assert.AreEqual(Doing.Walking, walker.Now, "back on his feet");
            // Up on a wall as high as his chest.
            walker.Teleport(high + new Vector3(0f, 0.1f, 1.9f), 0f);
            yield return Seconds(0.4f);
            Press(Key.Space);
            yield return Frame();
            yield return Frame();
            Assert.AreEqual(Doing.Climbing, walker.Now, "the jump key climbs when there is something to climb");
            Hold();
            yield return Seconds(1.6f);
            Assert.That(_player.transform.position.y - high.y, Is.InRange(1.4f, 1.65f), "standing on top of the wall");
            Assert.IsTrue(walker.Grounded);
            // Over a railing, and down on the other side.
            walker.Teleport(high + new Vector3(8f, 0.1f, 3.2f), 0f);
            yield return Seconds(0.4f);
            Press(Key.Space);
            yield return Seconds(1.8f);
            Hold();
            Assert.Greater(_player.transform.position.z, high.z + 4.2f, "over the railing");
            Assert.That(_player.transform.position.y - high.y, Is.InRange(-0.1f, 0.2f), "and down on the far side");
            Assert.AreEqual(PlayerHealth.Max, _health.Current, 0.01f);
            Object.Destroy(floor);
            Object.Destroy(wall);
            Object.Destroy(rail);
            walker.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
            yield return Seconds(0.5f);
        }

        [UnityTest]
        public IEnumerator HeFlipsRollsSlidesLeapsAndRunsAlongAWall()
        {
            yield return OnFoot();
            MunduUp();
            var walker = _player.GetComponent<PlayerWalker>();
            Vector3 high = _startPosition + Vector3.up * 60f;
            GameObject floor = Platform(high, new Vector3(60f, 1f, 60f));
            Press();
            yield return HeFlips(walker, high);
            // A roll from standing; a slide at a run, low enough to pass under a beam a metre up.
            walker.Teleport(high + new Vector3(0f, 0.1f, -20f), 0f);
            yield return Seconds(0.3f);
            yield return Tap(Key.LeftCtrl);
            Assert.AreEqual(Doing.Rolling, walker.Now, "rolls");
            yield return Seconds(1.2f);
            yield return HeSlidesUnderABeam(walker, high);
            // Along a wall: at a run, a jump beside it, and he is carried on by it longer than the jump alone would last.
            GameObject wall = Platform(high + new Vector3(0.95f, 4f, 0f), new Vector3(0.3f, 4f, 40f));
            walker.Teleport(high + new Vector3(0.3f, 0.1f, -16f), 0f);
            yield return Seconds(0.3f);
            Hold(Key.W, Key.LeftShift);
            yield return Seconds(1.2f);
            Hold(Key.W, Key.LeftShift, Key.Space);
            yield return Frame();
            yield return Frame();
            Hold(Key.W, Key.LeftShift);
            bool onWall = false;
            float air = 0f;
            for (int i = 0; i < 90; i++)
            {
                yield return Frame();
                onWall |= walker.Now == Doing.WallRunning;
                if (!walker.Grounded)
                {
                    air += 0.02f;
                }
            }
            Hold();
            Assert.IsTrue(onWall, "runs along the wall");
            Assert.That(air, Is.InRange(0.8f, 1.9f), "a few steps, no more");
            yield return Seconds(0.6f);
            Assert.AreEqual(Doing.Walking, walker.Now);
            Object.Destroy(floor);
            Object.Destroy(wall);
            walker.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
        }

        IEnumerator HeSlidesUnderABeam(PlayerWalker walker, Vector3 high)
        {
            GameObject beam = Platform(high + new Vector3(0f, 1.6f, -9f), new Vector3(4f, 0.4f, 0.4f));
            walker.Teleport(high + new Vector3(0f, 0.1f, -16f), 0f);
            yield return Seconds(0.3f);
            Hold(Key.W, Key.LeftShift);
            while (_player.transform.position.z < high.z - 11.4f)
            {
                yield return Frame();
            }

            Hold(Key.W, Key.LeftShift, Key.LeftCtrl);
            yield return Frame();
            yield return Frame();
            Assert.AreEqual(Doing.Sliding, walker.Now, "slides");
            Hold();
            yield return Seconds(1.4f);
            Assert.Greater(_player.transform.position.z, high.z - 8.6f, "under the beam and through");
            Assert.AreEqual(Doing.Walking, walker.Now, "up again");
            Object.Destroy(beam);
        }

        IEnumerator HeFlips(PlayerWalker walker, Vector3 high)
        {
            walker.Teleport(high + new Vector3(0f, 0.1f, -20f), 0f);
            yield return Seconds(0.4f);
            // A flip: up, a second push in the air, once round, and on his feet unhurt.
            yield return Tap(Key.Space);
            yield return Seconds(0.24f);
            yield return Tap(Key.Space);
            float round = 0f;
            float top = 0f;
            bool flipped = false;
            for (int i = 0; i < 80; i++)
            {
                yield return Frame();
                flipped |= walker.Now == Doing.Flipping;
                round = Mathf.Max(round, Mathf.Abs(walker.Spin));
                top = Mathf.Max(top, _player.transform.position.y - high.y);
            }
            Assert.IsTrue(flipped, "he flips");
            Assert.Greater(round, 300f, "right round");
            Assert.That(top, Is.InRange(0.8f, 1.8f), "higher than a jump, but no superman");
            Assert.AreEqual(Doing.Walking, walker.Now);
            Assert.AreEqual(0f, walker.Spin, 0.01f);
            Assert.AreEqual(PlayerHealth.Max, _health.Current, 0.01f);
        }

        [UnityTest]
        public IEnumerator AHardLandingAtARunIsRolledOut()
        {
            yield return OnFoot();
            MunduUp();
            var walker = _player.GetComponent<PlayerWalker>();
            Vector3 high = _startPosition + Vector3.up * 60f;
            GameObject step = Platform(high + Vector3.up * 3.2f, new Vector3(4f, 1f, 8f));
            GameObject floor = Platform(high, new Vector3(20f, 1f, 60f));
            walker.Teleport(high + new Vector3(0f, 3.3f, -2f), 0f);
            yield return Seconds(0.4f);
            Hold(Key.W, Key.LeftShift);
            bool fell = false;
            bool rolled = false;
            for (int i = 0; i < 180; i++)
            {
                yield return Frame();
                fell |= walker.Now == Doing.Falling;
                rolled |= walker.Now == Doing.Rolling;
            }
            Hold();
            Assert.IsTrue(fell, "he fell");
            Assert.IsTrue(rolled, "and rolled as he landed");
            Assert.That(_health.Current, Is.InRange(80f, 99.9f), "a 3 m drop rolled out hurts a little");
            Assert.AreEqual(Doing.Walking, walker.Now, "up and running again");
            _health.Restore();
            Object.Destroy(step);
            Object.Destroy(floor);
            walker.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
            yield return Seconds(0.5f);
        }

        [UnityTest]
        public IEnumerator OverABridgeParapetIsDownIntoTheRiverAndHeSwimsOut()
        {
            yield return OnFoot();
            yield return SetDown(RiverBridge());
            var walker = _player.GetComponent<PlayerWalker>();
            Vector4[] p = Idukki.World.WaterMap.All.Where(m => m.name == "Water").SelectMany(m => m.Points).ToArray();
            Assert.IsNotEmpty(p, "the world knows where its water is");
            // Every river bridge of the map: from the middle of the deck, over the wall on one side.
            int tried = 0;
            foreach (MeshCollider bridge in Object.FindObjectsByType<MeshCollider>())
            {
                if (!bridge.name.StartsWith("Bridge ", StringComparison.Ordinal))
                {
                    continue;
                }

                Vector3 mid = bridge.bounds.center;
                Vector4 nearest = default;
                float best = 1e9f;
                int at = 0;
                for (int i = 0; i < p.Length; i++)
                {
                    float d = (p[i].x - mid.x) * (p[i].x - mid.x) + (p[i].z - mid.z) * (p[i].z - mid.z);
                    if (d < best)
                    {
                        best = d;
                        nearest = p[i];
                        at = i;
                    }
                }
                Vector4 other = p[Mathf.Min(p.Length - 1, at + 1)];
                if ((other - nearest).magnitude > 6f)
                {
                    other = p[at - 1];
                }

                // the river runs across the road: downstream is over the side
                Vector3 flow = new Vector3(other.x - nearest.x, 0f, other.z - nearest.z).normalized;
                if (
                    !Physics.Raycast(
                        new Vector3(nearest.x, bridge.bounds.max.y + 3f, nearest.z),
                        Vector3.down,
                        out RaycastHit deck,
                        8f,
                        ~0,
                        QueryTriggerInteraction.Ignore
                    )
                    || deck.point.y < nearest.y + 1.5f
                )
                {
                    continue;
                }

                tried++;
                walker.Teleport(deck.point + Vector3.up * 0.1f, Quaternion.LookRotation(flow).eulerAngles.y);
                yield return Seconds(0.4f);
                float wall = -1f;
                Hold(Key.W);
                for (int i = 0; i < 240 && walker.Now != Doing.Climbing; i++)
                {
                    yield return Frame();
                    if (walker.FindClimb(flow, out _, out _, out wall))
                    {
                        Press(Key.Space, Key.W);
                    }
                }
                Assert.AreEqual(Doing.Climbing, walker.Now, bridge.name + ": he can get over the wall");
                Assert.That(walker.ClimbHeight, Is.InRange(0.8f, 1.2f), bridge.name + ": the wall is hip high");
                Hold();
                bool swam = false;
                for (int i = 0; i < 240 && !swam; i++)
                {
                    yield return Frame();
                    swam = walker.Now == Doing.Swimming;
                }
                Assert.IsTrue(
                    swam,
                    bridge.name
                        + ": he is in the river, swimming (depth "
                        + walker.WaterDepth.ToString("0.0", CultureInfo.InvariantCulture)
                        + " m)"
                );
                Assert.AreEqual(PlayerHealth.Max, _health.Current, 0.01f, "the water broke his fall");
                yield return Seconds(6f);
                Assert.That(walker.WaterDepth, Is.InRange(1.1f, 1.6f), bridge.name + ": up from the plunge and afloat with his head out");
                Vector3 bank = Quaternion.Euler(0f, 90f, 0f) * flow;
                walker.transform.rotation = Quaternion.LookRotation(bank);
                Hold(Key.W, Key.LeftShift);
                float swimming = 0f;
                for (int i = 0; i < 1500 && walker.WaterDepth > 0.3f; i++)
                {
                    yield return Frame();
                    if (walker.Now == Doing.Swimming)
                    {
                        Idukki.World.WaterMap.Find(walker.transform.position, out Idukki.World.Water w);
                        Vector3 own = walker.Velocity - w.Flow;
                        if (i > 100)
                        {
                            swimming = Mathf.Max(swimming, new Vector2(own.x, own.z).magnitude);
                        }
                    }
                }
                Hold();
                Assert.That(swimming, Is.InRange(1.2f, 2.2f), "swimming speed through the water");
                Physics.Raycast(
                    _player.transform.position + Vector3.up,
                    Vector3.down,
                    out RaycastHit under,
                    3f,
                    ~0,
                    QueryTriggerInteraction.Ignore
                );
                Assert.Less(
                    walker.WaterDepth,
                    0.31f,
                    $"{bridge.name}: he gets out on the bank ({walker.Now} at {_player.transform.position}, bed slopes "
                        + $"{Vector3.Angle(under.normal, Vector3.up):0}, on {(under.collider ? under.collider.name : "nothing")})"
                );
                Assert.AreEqual(Doing.Walking, walker.Now);
                break;
            }
            Assert.Greater(tried, 0, "a river bridge to jump from");
            walker.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
            yield return Seconds(0.5f);
        }
    }
}
