using System.Collections;
using System.Globalization;
using System.Linq;
using NUnit.Framework;
using OpenWorld.Player;
using OpenWorld.Rules.OnFoot;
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
            MeshCollider bridge = Object
                .FindObjectsByType<MeshCollider>()
                .FirstOrDefault(b => b.name.StartsWith("Bridge ", StringComparison.Ordinal) && OverTheRiver(b, out _, out _));
            Assert.IsNotNull(bridge, "a river bridge to jump from");
            Assert.IsTrue(OverTheRiver(bridge, out Vector3 deck, out Vector3 flow));
            // From the middle of the deck, over the wall on the side the river runs to.
            walker.Teleport(deck + Vector3.up * 0.1f, Quaternion.LookRotation(flow).eulerAngles.y);
            yield return Seconds(0.4f);
            yield return OverTheWall(walker, flow, bridge.name);
            yield return IntoTheRiverUnhurt(walker, bridge.name);
            walker.transform.rotation = Quaternion.LookRotation(Quaternion.Euler(0f, 90f, 0f) * flow);
            yield return HeSwimsToTheBank(walker, bridge.name);
            walker.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
            yield return Seconds(0.5f);
        }

        // Where the deck lies over the middle of the river, well above it, and which way the water runs: across the road, so over the side.
        static bool OverTheRiver(MeshCollider bridge, out Vector3 deck, out Vector3 flow)
        {
            Vector4[] p = OpenWorld.World.WaterMap.All.Where(m => m.name == "Water").SelectMany(m => m.Points).ToArray();
            Assert.IsNotEmpty(p, "the world knows where its water is");
            Vector3 mid = bridge.bounds.center;
            int at = Enumerable.Range(0, p.Length).OrderBy(i => new Vector2(p[i].x - mid.x, p[i].z - mid.z).sqrMagnitude).First();
            Vector4 nearest = p[at];
            Vector4 other = p[Mathf.Min(p.Length - 1, at + 1)];
            if ((other - nearest).magnitude > 6f)
            {
                other = p[at - 1];
            }

            flow = new Vector3(other.x - nearest.x, 0f, other.z - nearest.z).normalized;
            var above = new Vector3(nearest.x, bridge.bounds.max.y + 3f, nearest.z);
            bool there = Physics.Raycast(above, Vector3.down, out RaycastHit hit, 8f, ~0, QueryTriggerInteraction.Ignore);
            deck = hit.point;
            return there && deck.y >= nearest.y + 1.5f;
        }

        IEnumerator OverTheWall(PlayerWalker walker, Vector3 flow, string bridge)
        {
            Hold(Key.W);
            for (int i = 0; i < 240 && walker.Now != Doing.Climbing; i++)
            {
                yield return Frame();
                if (walker.FindClimb(flow, out _, out _, out _))
                {
                    Press(Key.Space, Key.W);
                }
            }

            Assert.AreEqual(Doing.Climbing, walker.Now, bridge + ": he can get over the wall");
            Assert.That(walker.ClimbHeight, Is.InRange(0.8f, 1.2f), bridge + ": the wall is hip high");
            Hold();
        }

        IEnumerator IntoTheRiverUnhurt(PlayerWalker walker, string bridge)
        {
            yield return Until(() => walker.Now == Doing.Swimming, 240f / FramesPerSecond);
            string deep = walker.WaterDepth.ToString("0.0", CultureInfo.InvariantCulture);
            Assert.AreEqual(Doing.Swimming, walker.Now, $"{bridge}: he is in the river, swimming (depth {deep} m)");
            Assert.AreEqual(PlayerHealth.Max, _health.Current, 0.01f, "the water broke his fall");
            yield return Seconds(6f);
            Assert.That(walker.WaterDepth, Is.InRange(1.1f, 1.6f), bridge + ": up from the plunge and afloat with his head out");
        }

        IEnumerator HeSwimsToTheBank(PlayerWalker walker, string bridge)
        {
            Hold(Key.W, Key.LeftShift);
            float swimming = 0f;
            for (int i = 0; i < 1500 && walker.WaterDepth > 0.3f; i++)
            {
                yield return Frame();
                if (i > 100 && walker.Now == Doing.Swimming)
                {
                    OpenWorld.World.WaterMap.Find(walker.transform.position, out OpenWorld.World.Water w);
                    Vector3 own = walker.Velocity - w.Flow;
                    swimming = Mathf.Max(swimming, new Vector2(own.x, own.z).magnitude);
                }
            }

            Hold();
            Assert.That(swimming, Is.InRange(1.2f, 2.2f), "swimming speed through the water");
            Vector3 he = _player.transform.position;
            Physics.Raycast(he + Vector3.up, Vector3.down, out RaycastHit under, 3f, ~0, QueryTriggerInteraction.Ignore);
            Assert.Less(
                walker.WaterDepth,
                0.31f,
                $"{bridge}: he gets out on the bank ({walker.Now} at {he}, bed slopes "
                    + $"{Vector3.Angle(under.normal, Vector3.up):0}, on {(under.collider ? under.collider.name : "nothing")})"
            );
            Assert.AreEqual(Doing.Walking, walker.Now);
        }
    }
}
