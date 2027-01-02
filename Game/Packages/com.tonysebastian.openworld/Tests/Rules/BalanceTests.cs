using System;
using NUnit.Framework;
using OpenWorld.Rules.Vehicles;

namespace OpenWorld.Tests.Editor
{
    /// <summary>What keeps a motorcycle up. Code tests, no engine.</summary>
    public sealed class BalanceTests
    {
        const float Wheelbase = 1.37f;

        // Lets it run as a body that the rule alone turns. Returns its lean in degrees.
        static float Run(Balance balance, bool ridden, float speed, float steered, float seconds, float lean = 0f)
        {
            const float dt = 0.02f;
            float turning = 0f;
            for (float t = 0f; t < seconds; t += dt)
            {
                float bend = Balance.ForTheBend(speed, steered, Wheelbase);
                turning += balance.Step(ridden, speed, bend, lean, turning, true, false, dt) * dt;
                lean += turning * dt * 180f / MathF.PI;
            }

            return lean;
        }

        [Test]
        public void LeftAloneItRestsOnItsStandToTheLeft()
        {
            var balance = new Balance();
            Assert.AreEqual(Balance.OnItsStand, Run(balance, false, 0f, 0f, 3f), 0.5f);
            Assert.IsTrue(balance.StandDown);
        }

        [Test]
        public void LeftAtSpeedItRunsOnAndFallsWhenItGetsSlowAndStandsAgainWhenItIsPickedUp()
        {
            var balance = new Balance();
            Assert.Less(Math.Abs(Run(balance, false, 12f, 0f, 2f)), 15f, "fast it keeps itself up");
            Assert.Greater(Math.Abs(Run(balance, false, 3f, 0f, 3f)), 24f, "slow it goes down");
            Assert.IsFalse(balance.StandDown, "nobody put its stand down");
            balance.Step(false, 0f, 0f, -80f, 0f, true, false, 0.02f);
            Assert.AreEqual(Balance.OnItsStand, Run(balance, false, 0f, 0f, 3f), 0.5f, "pushed up again it stands");
        }

        [Test]
        public void OnceTheStandBearsItNobodyElseHoldsIt()
        {
            var balance = new Balance();
            Assert.Less(balance.Step(false, 0f, 0f, 0f, 0f, true, true, 0.02f), 0f, "set down upright it is leaned over onto the stand");
            Assert.Zero(balance.Step(false, 0f, 0f, -8f, 0f, true, true, 0.02f), "the stand alone bears it");
            Assert.Zero(balance.Step(false, 0f, 0f, 30f, 0f, true, true, 0.02f), "fallen to the other side, nobody picks it up");
            Assert.NotZero(balance.Step(true, 0f, 0f, -8f, 0f, true, true, 0.02f), "a rider pulls it up off the stand");
        }

        [Test]
        public void NobodyHoldsOneThatIsPastSaving()
        {
            Assert.Zero(
                new Balance().Step(true, 0f, 0f, 80f, 0f, true, false, 0.02f),
                "flat on its side it stood up under him in a quarter of a second"
            );
            Assert.Zero(new Balance().Step(true, 12f, -Balance.MostLean, -60f, 0f, true, false, 0.02f));
            Assert.NotZero(new Balance().Step(true, 12f, 0f, Balance.MostLean, 0f, true, false, 0.02f), "the deepest bend he still holds");
        }

        [Test]
        public void StandingWithARiderItIsUprightOnHisFeet()
        {
            var balance = new Balance();
            Assert.AreEqual(0f, Run(balance, true, 0f, 20f, 3f, Balance.OnItsStand), 0.5f);
            Assert.IsFalse(balance.StandDown);
            Assert.AreEqual(1f, balance.FeetDown, 0.01f);
        }

        [Test]
        public void UnderWayItLeansIntoTheBendAsFarAsTheBendNeeds()
        {
            // 36 km/h on a circle of 20 metres: 10 * 10 / 20 = 5 metres a second squared against 9.81 is 27 degrees.
            float steered = MathF.Atan(Wheelbase / 20f) * 180f / MathF.PI;
            Assert.AreEqual(27f, Run(new Balance(), true, 10f, steered, 3f), 0.6f);
            Assert.AreEqual(-27f, Run(new Balance(), true, 10f, -steered, 3f), 0.6f);
        }

        [Test]
        public void NoFurtherThanTheFootrests()
        {
            Assert.AreEqual(Balance.MostLean, Balance.ForTheBend(25f, 20f, Wheelbase), 0.01f);
        }

        [Test]
        public void HisFeetAreUpOnceItRolls()
        {
            var balance = new Balance();
            Run(balance, true, 5f, 0f, 1f);
            Assert.Zero(balance.FeetDown);
        }
    }
}
