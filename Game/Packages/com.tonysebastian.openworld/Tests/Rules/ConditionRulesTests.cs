using NUnit.Framework;
using OpenWorld.Rules.Vehicles;

namespace OpenWorld.Tests
{
    /// <summary>The state a vehicle is in (OpenWorld.Rules.Vehicles.Condition), tried without the engine.</summary>
    public sealed class ConditionRulesTests
    {
        const float Step = 0.02f;

        [Test]
        public void AKerbCostsNothingAndAHardBlowALot()
        {
            Assert.AreEqual(0f, Condition.Cost(2f), "a nudge");
            Assert.That(Condition.Cost(5f), Is.InRange(2f, 6f), "a knock");
            Assert.That(Condition.Cost(14f), Is.InRange(24f, 36f), "50 km/h into a wall: he can go on");
            Assert.Greater(Condition.Harm(10f, true), Condition.Harm(10f, false), "worse at the engine");
        }

        [Test]
        public void ItPullsLessAsItGetsWorse()
        {
            var jeep = new Condition();
            Assert.AreEqual(1f, jeep.Power);
            jeep.Lose(85f, 0.5f);
            Assert.AreEqual(0.8f, jeep.Power, "smoking");
            jeep.Lose(10f, 0.5f);
            Assert.AreEqual(0.45f, jeep.Power, "failing");
            jeep.Lose(30f, 0.5f);
            Assert.AreEqual(0f, jeep.Power, "on fire");
        }

        [Test]
        public void AtNothingItCatchesFireOnceAndExplodesFourToSevenSecondsLater()
        {
            var jeep = new Condition();
            Assert.IsFalse(jeep.Lose(60f, 0f));
            Assert.IsTrue(jeep.Lose(60f, 0f), "it catches fire");
            Assert.IsTrue(jeep.OnFire);
            Assert.IsFalse(jeep.Lose(60f, 0f), "it cannot catch fire twice");
            Assert.AreEqual(4f, SecondsToExplode(jeep), 0.05f, "the shortest fire");

            var auto = new Condition();
            auto.Lose(200f, 1f);
            Assert.AreEqual(7f, SecondsToExplode(auto), 0.05f, "the longest");
        }

        [Test]
        public void HoweverHardItSmokesFirstAndOnlyThenItCanGoUp()
        {
            var jeep = new Condition();
            Assert.IsFalse(jeep.Struck(40f, true, 0f), "the hardest blow of all");
            Assert.Less(jeep.Health, Condition.Smokes);
            Assert.IsTrue(jeep.Struck(14f, true, 0.99f), "smoking, a hard one is the end");

            var lucky = new Condition();
            lucky.Struck(40f, true, 0f);
            Assert.IsFalse(lucky.Struck(3.5f, false, 0.9f), "a light one, and luck");
            Assert.IsFalse(lucky.Struck(3.5f, false, 0.9f), "and again");
            Assert.IsTrue(lucky.Struck(3.5f, false, 0.9f), "the third is always the end");
        }

        [Test]
        public void ItTakesManyKnocksBeforeItSmokes()
        {
            var jeep = new Condition();
            int knocks = 0;
            while (jeep.Health >= Condition.Smokes)
            {
                jeep.Struck(8f, true, 0f); // some 30 km/h into something, nose first
                knocks++;
            }

            Assert.That(knocks, Is.InRange(5, 10));
        }

        [Test]
        public void TheWreckBurnsForAWhileAndMayBeClearedLater()
        {
            var jeep = new Condition();
            Assert.IsTrue(jeep.Explode());
            Assert.IsFalse(jeep.Explode(), "only once");
            Assert.IsTrue(jeep.Wrecked);
            Assert.AreEqual(0f, jeep.Health);
            Assert.IsFalse(jeep.Lose(10f, 0.5f), "a wreck cannot be hurt further");

            bool burntOut = false;
            float time = 0f;
            while (!burntOut)
            {
                burntOut = jeep.Step(Step) == WhatBecameOfIt.BurntOut;
                time += Step;
            }

            Assert.AreEqual(Condition.BurnsFor, time, 0.05f);
            Assert.IsFalse(jeep.MayBeCleared, "not yet");
            for (float more = 0f; more < 30f; more += Step)
            {
                jeep.Step(Step);
            }

            Assert.IsTrue(jeep.MayBeCleared);
        }

        [Test]
        public void RepairedItIsAsNew()
        {
            var jeep = new Condition();
            jeep.Lose(300f, 0.5f);
            jeep.Explode();
            jeep.Repair();
            Assert.AreEqual(Condition.Full, jeep.Health);
            Assert.IsFalse(jeep.Wrecked);
            Assert.IsFalse(jeep.OnFire);
            Assert.AreEqual(1f, jeep.Power);
        }

        [Test]
        public void TheBlastKillsWhoeverIsInsideAndFallsOffWithTheDistance()
        {
            Assert.GreaterOrEqual(Condition.BlastHarm(0f, true), 100f);
            Assert.That(Condition.BlastHarm(1f, false), Is.InRange(70f, 95f), "beside it");
            Assert.That(Condition.BlastHarm(6f, false), Is.InRange(25f, 50f), "six metres off");
            Assert.AreEqual(0f, Condition.BlastHarm(9f, false), "out of its reach");
            Assert.AreEqual(0f, Condition.BlastHarm(20f, false));
            Assert.AreEqual(0.5f, Condition.BlastAt(4.5f), 0.001f);
        }

        static float SecondsToExplode(Condition vehicle)
        {
            float time = 0f;
            while (vehicle.Step(Step) != WhatBecameOfIt.Explodes)
            {
                time += Step;
            }

            return time;
        }

        [Test]
        public void AParkingKnockIsNotFeltAndBeingPutDownIsNoCrash()
        {
            Assert.IsFalse(Condition.Felt(0.5f, 0f));
            Assert.IsTrue(Condition.Felt(2f, 0f));
            Assert.IsFalse(Condition.Felt(20f, 0.3f), "it is just being put down");
        }
    }
}
