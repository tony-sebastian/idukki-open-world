using System.Numerics;
using NUnit.Framework;
using OpenWorld.Rules.Body;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Idukki.Tests
{
    /// <summary>The rules of a person's health (Idukki.Rules.Body), tried without the engine.</summary>
    public sealed class HealthRulesTests
    {
        const float Step = 0.02f;
        const float Gravity = 9.81f;

        [Test]
        public void ACrashHurtsByTheSpeedLostAtOnce()
        {
            Assert.AreEqual(0f, Health.DamageForImpact(3f), "what a belted driver shrugs off");
            Assert.That(Health.DamageForImpact(50f / 3.6f), Is.InRange(40f, 50f), "50 km/h into a wall");
            Assert.GreaterOrEqual(Health.DamageForImpact(100f / 3.6f), Health.Max, "100 km/h into a wall is fatal");
        }

        [Test]
        public void AFallHurtsByTheSpeedOfLanding()
        {
            Assert.AreEqual(0f, Health.DamageForFall(LandingFrom(1.8f)), "a drop a person lands");
            Assert.That(Health.DamageForFall(LandingFrom(3f)), Is.InRange(10f, 20f), "three metres");
            Assert.That(Health.DamageForFall(LandingFrom(8f)), Is.InRange(50f, 70f), "eight metres");
            Assert.GreaterOrEqual(Health.DamageForFall(LandingFrom(15f)), Health.Max, "fifteen metres is fatal");
        }

        [Test]
        public void ASuddenStopInAVehicleIsFeltAndOnlyOnce()
        {
            var health = new Health(HealthSpec.Player);
            var moving = new Vector3(0f, 0f, 14f);
            for (int i = 0; i < 10; i++)
            {
                health.FeelVehicle(moving, Step);
            }

            Assert.AreEqual(Health.Max, health.Current, "driving along costs nothing");

            for (int i = 0; i < 10; i++)
            {
                health.FeelVehicle(Vector3.Zero, Step);
            }

            float expected = Health.Max - Health.DamageForImpact(14f);
            Assert.AreEqual(expected, health.Current, 0.01f, "one crash, one hurt");
        }

        [Test]
        public void HardBrakingDoesNotHurt()
        {
            var health = new Health(HealthSpec.Player);
            for (float speed = 25f; speed > 0f; speed -= 9f * Step)
            {
                health.FeelVehicle(new Vector3(0f, 0f, speed), Step);
            }

            Assert.AreEqual(Health.Max, health.Current, "braking as hard as tyres can is no impact");
        }

        [Test]
        public void BeingPutDownSomewhereIsNotAnImpact()
        {
            var health = new Health(HealthSpec.Player);
            for (int i = 0; i < 10; i++)
            {
                health.FeelVehicle(new Vector3(0f, 0f, 20f), Step);
            }

            health.ForgetMotion();
            for (int i = 0; i < 10; i++)
            {
                health.FeelVehicle(Vector3.Zero, Step);
            }

            Assert.AreEqual(Health.Max, health.Current);
        }

        [Test]
        public void LeftAloneHealthComesBackSlowlyAndOnlyToHalf()
        {
            var health = new Health(HealthSpec.Player);
            health.Damage(80f);
            Pass(health, 5.5f);
            Assert.AreEqual(20f, health.Current, 0.01f, "nothing for the first six seconds");

            Pass(health, 4.5f);
            Assert.That(health.Current, Is.InRange(27f, 32f), "then two and a half a second");

            Pass(health, 60f);
            Assert.AreEqual(50f, health.Current, 0.01f, "to half and no further");

            var lightlyHurt = new Health(HealthSpec.Player);
            lightlyHurt.Damage(20f);
            Pass(lightlyHurt, 60f);
            Assert.AreEqual(80f, lightlyHurt.Current, 0.01f, "above half nothing comes back by itself");
        }

        [Test]
        public void AtZeroHeIsKnockedOutAndComesRoundWhole()
        {
            var health = new Health(HealthSpec.Player);
            int knockedOut = 0;
            int restored = 0;
            float lost = 0f;
            health.KnockedOut += () => knockedOut++;
            health.Restored += () => restored++;
            health.Damaged += amount => lost += amount;

            health.Damage(130f);
            Assert.IsTrue(health.IsDown);
            Assert.AreEqual(0f, health.Current);
            Assert.AreEqual(1, knockedOut);
            Assert.AreEqual(130f, lost);

            health.Damage(10f);
            Assert.AreEqual(130f, lost, "knocked out, he cannot be hurt further");

            Pass(health, 3f);
            Assert.IsTrue(health.IsDown, "still down after three seconds");

            Pass(health, 1f);
            Assert.IsFalse(health.IsDown);
            Assert.AreEqual(Health.Max, health.Current);
            Assert.AreEqual(1, restored);
        }

        [Test]
        public void ALoadedGameNeverBringsHimBackKnockedOutOrOverFull()
        {
            var health = new Health(HealthSpec.Player);
            health.Set(0f);
            Assert.AreEqual(1f, health.Current);
            health.Set(500f);
            Assert.AreEqual(Health.Max, health.Current);
            health.Set(42f);
            Assert.AreEqual(0.42f, health.Fraction, 0.0001f);
        }

        [Test]
        public void AStepOfHealthAllocatesNothing()
        {
            var health = new Health(HealthSpec.Player);
            var speed = new Vector3(0f, 0f, 10f);
            health.Damage(10f);
            health.FeelVehicle(speed, Step);
            health.Step(Step);

            Assert.That(() => health.FeelVehicle(speed, Step), Is.Not.AllocatingGCMemory());
            Assert.That(() => health.Step(Step), Is.Not.AllocatingGCMemory());
        }

        static float LandingFrom(float metres)
        {
            return System.MathF.Sqrt(2f * Gravity * metres);
        }

        static void Pass(Health health, float seconds)
        {
            for (float time = 0f; time < seconds; time += Step)
            {
                health.Step(Step);
            }
        }
    }
}
