using System;
using System.Linq;
using NUnit.Framework;
using OpenWorld.Rules.Touch;

namespace Idukki.Tests
{
    public sealed partial class TouchRulesTests
    {
        [Test]
        public void OnlyWhatMeansSomethingIsOnTheScreen()
        {
            Assert.IsFalse(Sight().Shows(TouchControl.Enter), "no vehicle near");
            Assert.IsTrue(Sight(vehicle: true).Shows(TouchControl.Enter));
            Assert.IsFalse(Sight().Shows(TouchControl.Talk), "nobody there");
            Assert.IsTrue(Sight(talk: true).Shows(TouchControl.Talk));
            Assert.IsFalse(Sight(swims: true).Shows(TouchControl.Strike), "not while he swims");
            Assert.IsTrue(Sight(swims: true).Shows(TouchControl.Dive), "but dive he can");
            Assert.IsFalse(Sight(driving: true).Shows(TouchControl.Jump));
            Assert.IsFalse(Sight(driving: true).Shows(TouchControl.Enter), "not at speed");
            Assert.IsTrue(Sight(driving: true, canGetOut: true).Shows(TouchControl.Enter));
            foreach (TouchControl control in TouchLayout.All)
            {
                Assert.IsFalse(Sight(menu: true).Shows(control), control + " while a menu is open");
            }
        }

        [Test]
        public void EachWayOfSteeringHasItsOwnControls()
        {
            Assert.IsTrue(Sight(driving: true, steering: Steering.Arrows).Shows(TouchControl.SteerLeft));
            Assert.IsFalse(Sight(driving: true, steering: Steering.Arrows).Shows(TouchControl.Wheel));
            Assert.IsTrue(Sight(driving: true, steering: Steering.Wheel).Shows(TouchControl.Wheel));
            Assert.IsFalse(Sight(driving: true, steering: Steering.Wheel).Shows(TouchControl.SteerRight));
            Assert.IsFalse(Sight(driving: true, steering: Steering.Tilt).Shows(TouchControl.SteerLeft));
            Assert.IsFalse(Sight(driving: true, steering: Steering.Tilt).Shows(TouchControl.Wheel));
        }

        [Test]
        public void TheScreenIsNeverCrowded()
        {
            Assert.LessOrEqual(
                Count(Sight()),
                7,
                "on foot (the seventh is the owner's wish of 2026-12-31: a control of its own to sprint)"
            );
            Assert.LessOrEqual(Count(Sight(vehicle: true, talk: true)), 9, "on foot with everything offered");
            Assert.LessOrEqual(Count(Sight(driving: true)), 7, "at the wheel");
        }

        [Test]
        public void NothingLiesOverAnythingElseThatIsThereAtTheSameTime([Values(1.78f, 2.0f, 2.22f)] float wide)
        {
            var layout = new TouchLayout();
            foreach (
                TouchSight sight in new[]
                {
                    Sight(vehicle: true, talk: true),
                    Sight(driving: true, canGetOut: true, work: true, side: true),
                    Sight(driving: true, canGetOut: true, work: true, side: true, steering: Steering.Wheel),
                }
            )
            {
                TouchControl[] there = TouchLayout.All.Where(sight.Shows).ToArray();
                foreach (TouchControl a in there)
                {
                    TouchPlace place = layout.Of(a);
                    float x = TouchLayout.FromLeft(place, wide);
                    float across = place.Size * TouchLayout.Broad(a) / 2;
                    Assert.That(x - across, Is.GreaterThanOrEqualTo(0.02f), a + " is clear of the screen's edge");
                    Assert.That(x + across, Is.LessThanOrEqualTo(wide - 0.02f), a + " is clear of the screen's edge");
                    for (int i = 0; i <= 400; i++)
                    {
                        float px = x + across * (i % 21 / 10f - 1f);
                        float py = place.Up + place.Size * (i / 21 / 19f - 0.5f);
                        if (layout.Off(a, px, py, wide) > 1f)
                        {
                            continue;
                        }

                        foreach (TouchControl b in there.Where(b => b != a))
                        {
                            Assert.Greater(layout.Off(b, px, py, wide), 1f, $"{a} and {b} on a screen {wide} wide");
                        }
                    }
                }
            }
        }

        [Test]
        public void AnOfferIsPressedAnywhereOnItsWordsAndNotBesideThem()
        {
            var layout = new TouchLayout();
            TouchPlace enter = layout.Of(TouchControl.Enter);
            float x = TouchLayout.FromLeft(enter, Wide);
            Assert.LessOrEqual(layout.Off(TouchControl.Enter, x + enter.Size * 1.4f, enter.Up, Wide), 1f);
            Assert.Greater(layout.Off(TouchControl.Enter, x + enter.Size * 1.6f, enter.Up, Wide), 1f);
            Assert.Greater(layout.Off(TouchControl.Enter, x, enter.Up + enter.Size * 0.55f, Wide), 1f);
        }

        /// <summary>The owner, 2027-01-01: "I am still seeing press F to enter ... that should not be shown in Android".</summary>
        [Test]
        public void EveryButtonSaysWhatItDoesAndNoneNamesAKey()
        {
            var offers = new TouchOffers(false, false, "Sleep till morning", "Take passengers");
            string style = System.IO.File.ReadAllText("Assets/_Project/UI/Touch/Touch.uss");
            foreach (bool driving in new[] { false, true })
            {
                foreach (TouchControl control in TouchLayout.All)
                {
                    TouchWord on = TouchWords.On(control, Sight(driving: driving), offers);
                    Assert.IsTrue(on.Word.Length != 1 && !on.Word.Contains("ress "), $"{control}: {on.Word}");
                    if (on.Sign.Length > 0)
                    {
                        Assert.IsTrue(
                            System.IO.File.Exists($"Assets/_Project/UI/Touch/Signs/{on.Sign}.png"),
                            $"{control}: the sign {on.Sign}"
                        );
                        StringAssert.Contains($".sign--{on.Sign} ", style, $"{control}: its sign is shown");
                    }
                }
            }

            Assert.AreEqual(
                "Sleep till morning",
                TouchWords.On(TouchControl.Talk, Sight(talk: true), offers).Word,
                "his house's offers have a button"
            );
            Assert.AreEqual("Get out", TouchWords.On(TouchControl.Enter, Sight(driving: true), offers).Word);
            Assert.AreEqual("Up", TouchWords.On(TouchControl.Jump, Sight(swims: true), offers).Word);
            Assert.AreEqual("Under", TouchWords.On(TouchControl.Dive, Sight(swims: true), offers).Word);
            Assert.AreEqual("Roll", TouchWords.On(TouchControl.Dive, Sight(), offers).Word, "that is what it does on dry land");
            Assert.AreEqual("Set upright", TouchWords.On(TouchControl.Enter, Sight(), new TouchOffers(true, false, "", "")).Word);
        }

        [Test]
        public void AButtonSaysItsWordUntilItIsKnownAndThatIsKept()
        {
            var learned = new TouchLearned();
            var hands = new TouchHands();
            var layout = new TouchLayout();
            for (int i = 0; i < TouchLearned.Times; i++)
            {
                Assert.IsFalse(learned.Knows(TouchControl.Jump));
                hands.Read(new[] { On(TouchControl.Jump) }, layout, Sight(), Wide);
                learned.Use(hands, 0.02f);
                Assert.AreEqual(i == TouchLearned.Times - 1, learned.Knows(TouchControl.Jump), "held, it counts once");
                learned.Use(hands, 0.02f);
                hands.Read(Array.Empty<Finger>(), layout, Sight(), Wide);
                learned.Use(hands, 0.02f);
            }

            hands.Read(new[] { new Finger(1, 0.4f, 0.3f), new Finger(2, 1.2f, 0.6f) }, layout, Sight(), Wide);
            hands.Read(new[] { new Finger(1, 0.4f, 0.45f), new Finger(2, 0.8f, 0.6f) }, layout, Sight(), Wide);
            Assert.IsFalse(learned.KnowsTheStick || learned.KnowsLooking);
            Assert.IsTrue(learned.Use(hands, 3f), "there is something to keep");
            for (int i = 0; i < 5; i++)
            {
                learned.Use(hands, 0f);
            }

            TouchLearned again = TouchLearned.Read(learned.Write());
            Assert.IsTrue(again.Knows(TouchControl.Jump) && again.KnowsTheStick && again.KnowsLooking);
            Assert.IsFalse(again.Knows(TouchControl.Horn));
            Assert.IsFalse(TouchLearned.Read("x,,9999999999").KnowsTheStick, "a spoilt line teaches nothing");
        }
    }
}
