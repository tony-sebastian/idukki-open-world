using System.Numerics;
using NUnit.Framework;
using OpenWorld.Rules;
using OpenWorld.Rules.Body;

namespace Idukki.Tests
{
    /// <summary>Which way he faces, how his movements begin, and the way into a seat (Rules/Body).</summary>
    public sealed class BodyRulesTests
    {
        const float Picture = 0.02f;

        static float After(Facing body, FacingSight sight, float seconds)
        {
            for (float t = 0f; t < seconds; t += Picture)
            {
                body.Step(sight, Picture);
            }

            return body.Heading;
        }

        static Facing Facing(float heading)
        {
            var body = new Facing();
            body.Step(new FacingSight { View = heading, SetDown = true }, Picture);
            return body;
        }

        [Test]
        public void TheSpringIsTheEnginesOwn()
        {
            float mine = 350f;
            float his = 350f;
            float mySpeed = 0f;
            float hisSpeed = 0f;
            for (int i = 0; i < 60; i++)
            {
                mine = Maths.SmoothDampAngle(mine, 80f, ref mySpeed, 0.13f, 720f, Picture);
                his = UnityEngine.Mathf.SmoothDampAngle(his, 80f, ref hisSpeed, 0.13f, 720f, Picture);
                Assert.AreEqual(his, mine, 0.02f, "picture " + i);
            }
        }

        [Test]
        public void HeTurnsWhereHeGoesTheShorterWayRound()
        {
            Facing body = Facing(350f);
            float half = After(
                body,
                new FacingSight
                {
                    View = 350f,
                    Goes = true,
                    Going = 20f,
                    SeenFromOutside = true,
                },
                0.1f
            );
            Assert.That(half, Is.InRange(350f, 380f));
            Assert.AreEqual(0f, Maths.DeltaAngle(After(body, new FacingSight { Goes = true, Going = 20f }, 1f), 20f), 0.5f);
        }

        [Test]
        public void StandingHeCanBeLookedAtFromAllSides()
        {
            Facing body = Facing(0f);
            Assert.AreEqual(0f, After(body, new FacingSight { View = 170f, SeenFromOutside = true }, 2f));
        }

        [Test]
        public void ThroughHisOwnEyesTheBodyComesAlongOnceTheNeckIsTurnedFarEnough()
        {
            Facing body = Facing(0f);
            Assert.AreEqual(0f, After(body, new FacingSight { View = 60f }, 1f), "a neck turns that far");
            Assert.That(After(body, new FacingSight { View = 90f }, 2f), Is.InRange(80f, 91f));
        }

        [Test]
        public void HeStrikesAtWhatHeLooksAt()
        {
            Assert.AreEqual(
                90f,
                After(
                    Facing(0f),
                    new FacingSight
                    {
                        View = 90f,
                        Goes = true,
                        Going = 180f,
                        Strikes = true,
                    },
                    0.6f
                ),
                1f
            );
        }

        [Test]
        public void HeClimbsOverTheSillAndSits()
        {
            var way = new IntoTheSeat();
            var stands = new Vector3(1.6f, 0f, 0f);
            var seat = new Vector3(0.36f, 0.4f, -0.2f);
            way.Begin(stands);
            Vector3 at = way.Step(seat, true, 0f);
            Assert.AreEqual(0f, Vector3.Distance(at, stands), 1e-4f);
            float highest = 0f;
            for (int i = 0; i < 60 && way.UnderWay; i++)
            {
                at = way.Step(seat, true, Picture);
                highest = System.Math.Max(highest, at.Y);
            }

            Assert.IsFalse(way.UnderWay);
            Assert.AreEqual(0f, Vector3.Distance(at, seat), 1e-4f);
            Assert.Greater(highest, seat.Y, "over the sill, not through the door");
        }

        [Test]
        public void ItIsNotSeenWhenHeWasPutThere()
        {
            Assert.IsTrue(IntoTheSeat.IsSeen(1.5f, 1f, 60f));
            Assert.IsFalse(IntoTheSeat.IsSeen(80f, 1f, 60f));
            Assert.IsFalse(IntoTheSeat.IsSeen(1.5f, 0f, 60f), "it lies on its side");
        }

        [Test]
        public void TheLegsKeepUpWithTheGround()
        {
            Assert.AreEqual((0f, 1f), StepsAtSpeed.For(0f, 1.35f, 4.2f), "standing");
            Assert.AreEqual(1f, StepsAtSpeed.For(2f, 1.35f, 4.2f).Rate, "the blend does it");
            for (float speed = 0.3f; speed < 7f; speed += 0.1f)
            {
                (float clip, float rate) = StepsAtSpeed.For(speed, 1.35f, 4.2f, 0.95f);
                Assert.AreEqual(speed, clip * rate * 0.95f, 1e-3f, "his feet stay where he sets them");
            }

            Assert.Less(StepsAtSpeed.For(0.7f, 1.35f, 4.2f).Rate, 1f, "slower: fewer steps");
            Assert.Less(StepsAtSpeed.For(0.7f, 1.35f, 4.2f).Clip, 1.35f, "and shorter ones");
            Assert.Greater(StepsAtSpeed.For(5f, 1.35f, 4.2f).Rate, 1f);
        }
    }
}
