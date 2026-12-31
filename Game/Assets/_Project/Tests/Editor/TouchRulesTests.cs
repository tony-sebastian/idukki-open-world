using System;
using System.Collections.Generic;
using System.Linq;
using Idukki.Rules.Touch;
using NUnit.Framework;

namespace Idukki.Tests
{
    /// <summary>The controls on a phone's screen (Rules/Touch): the stick, which buttons are there, and the player's own arrangement.</summary>
    public sealed class TouchRulesTests
    {
        static TouchSight Sight(
            bool driving = false,
            bool vehicle = false,
            bool talk = false,
            bool swims = false,
            bool menu = false,
            bool work = false,
            bool side = false,
            bool canGetOut = false,
            Steering steering = Steering.Arrows
        )
        {
            return new TouchSight(driving, vehicle, talk, swims, false, false, canGetOut, work, side, menu, steering);
        }

        static int Count(TouchSight sight)
        {
            var seldom = new HashSet<TouchControl> { TouchControl.Menu, TouchControl.Map, TouchControl.View };
            return TouchLayout.All.Count(c => sight.Shows(c) && !seldom.Contains(c));
        }

        [Test]
        public void TheStickLiesWhereTheThumbComesDownAndARestingThumbMovesNothing()
        {
            var stick = new TouchStick(100f);
            stick.Press(300f, 200f);
            Assert.IsTrue(stick.Held);
            stick.Move(306f, 204f);
            Assert.AreEqual(0f, stick.X);
            Assert.AreEqual(0f, stick.Y);
            stick.Move(300f, 260f);
            Assert.That(stick.Y, Is.InRange(0.4f, 0.65f), "half pushed, half the pace");
            Assert.IsFalse(stick.Running);
        }

        [Test]
        public void TheStickAloneWalksHimAndTheButtonMakesHimRun()
        {
            var stick = new TouchStick(100f);
            stick.Press(0f, 0f);
            stick.Move(0f, 100f);
            Assert.AreEqual(1f, stick.Y, 1e-3f);
            Assert.IsFalse(stick.Running, "at the rim he walks");
            stick.ToggleSprint();
            Assert.IsTrue(stick.Running);
            stick.Move(40f, 60f);
            Assert.IsTrue(stick.Running, "whichever way he turns");
            stick.ToggleSprint();
            Assert.IsFalse(stick.Running, "once more and he walks");
            stick.ToggleSprint();
            stick.Release();
            Assert.IsFalse(stick.Running || stick.Sprints, "it ends with the thumb");
        }

        [Test]
        public void SlidUpToTheButtonHeRunsAndTheButtonCanTakeItBack()
        {
            var stick = new TouchStick(0.17f);
            stick.Press(0.3f, 0.3f);
            stick.Move(0.3f, 0.55f);
            Assert.IsFalse(stick.Running, "a little beyond the rim is nothing yet");
            stick.Move(0.3f, 0.66f);
            Assert.IsTrue(stick.Running, "the thumb is at the button");
            stick.ToggleSprint();
            stick.Move(0.3f, 0.67f);
            Assert.IsFalse(stick.Running);
        }

        [Test]
        public void TheSprintButtonOfTheHandsWorksBeforeAndWhileHeGoes()
        {
            var hands = new TouchHands();
            var layout = new TouchLayout();
            TouchPlace button = layout.Of(TouchControl.Sprint);
            var thumb = new Finger(1, 0.3f, 0.3f);
            var ahead = new Finger(1, 0.3f, 0.45f);
            var tap = new Finger(2, button.Side, button.Up);
            hands.Read(new[] { tap }, layout, Sight(), 2f);
            hands.Read(Array.Empty<Finger>(), layout, Sight(), 2f);
            Assert.IsTrue(hands.Stick.Sprints);
            Assert.IsFalse(hands.Stick.Running, "he stands");
            hands.Read(new[] { thumb }, layout, Sight(), 2f);
            hands.Read(new[] { ahead }, layout, Sight(), 2f);
            Assert.IsTrue(hands.Stick.Running);
            hands.Read(new[] { ahead, tap }, layout, Sight(), 2f);
            hands.Read(new[] { ahead, tap }, layout, Sight(), 2f);
            Assert.IsFalse(hands.Stick.Running, "one tap is one tap, however long it is held");
        }

        [Test]
        public void TheStickComesAlongSoThatTurningRoundIsShort()
        {
            var stick = new TouchStick(100f);
            stick.Press(0f, 0f);
            stick.Move(0f, 400f);
            Assert.AreEqual(1f, stick.Y, 1e-3f);
            Assert.AreEqual(300f, stick.MiddleY, 1e-2f, "it came along");
            stick.Move(0f, 250f);
            Assert.Less(stick.Y, 0f, "a short way back turns him round");
        }

        [Test]
        public void PushedFarAheadAndLetGoHeRunsOnUntilTheStickIsTouched()
        {
            var stick = new TouchStick(0.17f);
            stick.Press(0.3f, 0.3f);
            stick.Move(0.3f, 0.75f);
            stick.Release();
            Assert.IsTrue(stick.RunsOn && stick.Running && !stick.Held);
            Assert.AreEqual(1f, stick.Y, 0.001f);

            stick.Press(0.3f, 0.3f);
            Assert.IsFalse(stick.RunsOn || stick.Running);
            stick.Move(0.3f, 0.48f);
            stick.Release();
            Assert.AreEqual(0f, stick.Y, "an ordinary run ends with the thumb");

            stick.Press(0.3f, 0.3f);
            stick.Move(0.8f, 0.4f);
            stick.Release();
            Assert.IsFalse(stick.RunsOn, "sideways is no running on");
        }

        [Test]
        public void HeRunsOnWhileTheThumbIsLiftedAndStandsWhenTheMenuOpens()
        {
            var hands = new TouchHands();
            var layout = new TouchLayout();
            hands.Read(new[] { new Finger(1, 0.3f, 0.3f) }, layout, Sight(), 2f);
            hands.Read(new[] { new Finger(1, 0.3f, 0.75f) }, layout, Sight(), 2f);
            hands.Read(Array.Empty<Finger>(), layout, Sight(), 2f);
            hands.Read(Array.Empty<Finger>(), layout, Sight(), 2f);
            Assert.IsTrue(hands.Stick.RunsOn);
            hands.Read(Array.Empty<Finger>(), layout, Sight(menu: true), 2f);
            Assert.IsFalse(hands.Stick.RunsOn || hands.Stick.Running);
        }

        [Test]
        public void TheThumbThatStrikesAlsoTurnsHim()
        {
            var hands = new TouchHands();
            var layout = new TouchLayout();
            TouchPlace strike = layout.Of(TouchControl.Strike);
            float x = TouchLayout.FromLeft(strike, 2f);
            hands.Read(new[] { new Finger(1, x, strike.Up) }, layout, Sight(), 2f);
            hands.Read(new[] { new Finger(1, x + 0.2f, strike.Up) }, layout, Sight(), 2f);
            Assert.IsTrue(hands.IsDown(TouchControl.Strike));
            Assert.AreEqual(0.2f, hands.LookX, 0.001f);
        }

        [Test]
        public void ItIsNeverPushedFurtherThanItsRim()
        {
            var stick = new TouchStick(50f);
            stick.Press(10f, 10f);
            for (int a = 0; a < 360; a += 15)
            {
                stick.Move(10f + (float)Math.Cos(a * Math.PI / 180) * 500f, 10f + (float)Math.Sin(a * Math.PI / 180) * 500f);
                Assert.That(Math.Sqrt(stick.X * stick.X + stick.Y * stick.Y), Is.LessThanOrEqualTo(1.0001));
            }
        }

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
                for (int i = 0; i < there.Length; i++)
                {
                    TouchPlace a = layout.Of(there[i]);
                    float ax = TouchLayout.FromLeft(a, wide);
                    Assert.That(ax - a.Size / 2, Is.GreaterThanOrEqualTo(0f), there[i] + " is on the screen");
                    Assert.That(ax + a.Size / 2, Is.LessThanOrEqualTo(wide), there[i] + " is on the screen");
                    for (int j = i + 1; j < there.Length; j++)
                    {
                        TouchPlace b = layout.Of(there[j]);
                        double apart = Math.Sqrt(Math.Pow(ax - TouchLayout.FromLeft(b, wide), 2) + Math.Pow(a.Up - b.Up, 2));
                        Assert.That(
                            apart,
                            Is.GreaterThan((a.Size + b.Size) / 2 - 0.005),
                            $"{there[i]} and {there[j]} on a screen {wide} wide"
                        );
                    }
                }
            }
        }

        [Test]
        public void HeMovesAControlAndItIsKept()
        {
            var layout = new TouchLayout();
            layout.Move(TouchControl.Jump, 1.2f, 0.5f, 2f);
            layout.Resize(TouchControl.Jump, 0.25f, 2f);
            layout.SeeThrough(0.8f);
            TouchLayout again = TouchLayout.Read(layout.Write());
            Assert.AreEqual(-0.8f, again.Of(TouchControl.Jump).Side, 1e-3f, "from the right edge, on whose side it lies");
            Assert.AreEqual(0.5f, again.Of(TouchControl.Jump).Up, 1e-3f);
            Assert.AreEqual(0.25f, again.Of(TouchControl.Jump).Size, 1e-3f);
            Assert.AreEqual(0.8f, again.Solid, 1e-3f);
            layout.PutBack();
            Assert.AreEqual(new TouchLayout().Of(TouchControl.Jump).Up, layout.Of(TouchControl.Jump).Up);
        }

        [Test]
        public void NothingCanBeLostOffTheScreenOrMadeTooSmall()
        {
            var layout = new TouchLayout();
            layout.Move(TouchControl.Gas, 99f, -3f, 2f);
            TouchPlace gas = layout.Of(TouchControl.Gas);
            Assert.That(TouchLayout.FromLeft(gas, 2f) + gas.Size / 2, Is.LessThanOrEqualTo(2.0001f));
            Assert.That(gas.Up - gas.Size / 2, Is.GreaterThanOrEqualTo(-0.0001f));
            layout.Resize(TouchControl.Gas, 0.0001f, 2f);
            Assert.AreEqual(TouchLayout.Smallest, layout.Of(TouchControl.Gas).Size, 1e-4f);
        }

        [Test]
        public void ASpoiltLineIsReadAsFarAsItGoes(
            [Values("", null, "garbage", "2;0.5", "1", "1;NaN;1:9,9,9", "1;0.7;1:a,b,c;999:0.1,0.1,0.1")] string line
        )
        {
            TouchLayout layout = TouchLayout.Read(line);
            Assert.AreEqual(new TouchLayout().Of(TouchControl.Jump).Side, layout.Of(TouchControl.Jump).Side);
            Assert.That(layout.Solid, Is.InRange(TouchLayout.Faintest, 1f));
        }

        const float Wide = 2f;

        static Finger On(TouchControl control, int id = 1)
        {
            TouchPlace place = new TouchLayout().Of(control);
            return new Finger(id, TouchLayout.FromLeft(place, Wide), place.Up);
        }

        [Test]
        public void AThumbOnAButtonPressesItUntilItIsLifted()
        {
            var hands = new TouchHands();
            var layout = new TouchLayout();
            hands.Read(new[] { On(TouchControl.Jump) }, layout, Sight(), Wide);
            Assert.IsTrue(hands.IsDown(TouchControl.Jump));
            Assert.IsFalse(hands.IsDown(TouchControl.Strike));
            hands.Read(new[] { new Finger(1, 1.0f, 0.6f) }, layout, Sight(), Wide);
            Assert.IsTrue(hands.IsDown(TouchControl.Jump), "slid off it, it is still held");
            Assert.AreEqual(0f, hands.LookX, "and does not turn the view");
            hands.Read(Array.Empty<Finger>(), layout, Sight(), Wide);
            Assert.IsFalse(hands.IsDown(TouchControl.Jump));
        }

        [Test]
        public void HeWalksWithOneThumbAndLooksAboutWithTheOther()
        {
            var hands = new TouchHands();
            var layout = new TouchLayout();
            hands.Read(new[] { new Finger(1, 0.4f, 0.3f), new Finger(2, 1.2f, 0.6f) }, layout, Sight(), Wide);
            hands.Read(new[] { new Finger(1, 0.4f, 0.5f), new Finger(2, 1.3f, 0.55f) }, layout, Sight(), Wide);
            Assert.AreEqual(1f, hands.Stick.Y, 1e-3f, "forward");
            Assert.IsFalse(hands.Stick.Running, "the stick alone walks him");
            Assert.AreEqual(0.1f, hands.LookX, 1e-3f);
            Assert.AreEqual(-0.05f, hands.LookY, 1e-3f);
            hands.Read(new[] { new Finger(2, 1.3f, 0.55f) }, layout, Sight(), Wide);
            Assert.IsFalse(hands.Stick.Held);
            Assert.AreEqual(0f, hands.LookX);
        }

        [Test]
        public void HeGivesGasAndSteersAtTheSameTime()
        {
            var hands = new TouchHands();
            TouchSight sight = Sight(driving: true);
            hands.Read(new[] { On(TouchControl.Gas), On(TouchControl.SteerRight, 2) }, new TouchLayout(), sight, Wide);
            Assert.IsTrue(hands.IsDown(TouchControl.Gas));
            Assert.AreEqual(1f, hands.Steer(Steering.Arrows, 0f));
        }

        [Test]
        public void TheWheelTurnsWithTheThumbAndBackWhenItIsLetGo()
        {
            var hands = new TouchHands();
            var layout = new TouchLayout();
            TouchSight sight = Sight(driving: true, steering: Steering.Wheel);
            TouchPlace wheel = layout.Of(TouchControl.Wheel);
            float x = TouchLayout.FromLeft(wheel, Wide);
            float r = wheel.Size * 0.4f;
            hands.Read(new[] { new Finger(1, x, wheel.Up + r) }, layout, sight, Wide);
            for (int a = 5; a <= 60; a += 5)
            {
                hands.Read(
                    new[] { new Finger(1, x + (float)Math.Sin(a * Math.PI / 180) * r, wheel.Up + (float)Math.Cos(a * Math.PI / 180) * r) },
                    layout,
                    sight,
                    Wide
                );
            }

            Assert.AreEqual(60f, hands.WheelTurn, 0.5f);
            Assert.That(hands.Steer(Steering.Wheel, 0f), Is.InRange(0.5f, 0.6f));
            hands.Read(Array.Empty<Finger>(), layout, sight, Wide);
            Assert.AreEqual(0f, hands.Steer(Steering.Wheel, 0f));
        }

        [Test]
        public void ATiltedPhoneSteersAndALevelOneDoesNot()
        {
            var hands = new TouchHands();
            Assert.AreEqual(0f, hands.Steer(Steering.Tilt, 2f));
            Assert.That(hands.Steer(Steering.Tilt, 15f), Is.InRange(0.4f, 0.6f));
            Assert.AreEqual(-1f, hands.Steer(Steering.Tilt, -60f));
        }

        [Test]
        public void WhenHeGetsInTheStickLetsGo()
        {
            var hands = new TouchHands();
            var layout = new TouchLayout();
            hands.Read(new[] { new Finger(1, 0.4f, 0.3f) }, layout, Sight(), Wide);
            hands.Read(new[] { new Finger(1, 0.4f, 0.5f) }, layout, Sight(), Wide);
            Assert.IsTrue(hands.Stick.Held);
            hands.Read(new[] { new Finger(1, 0.4f, 0.5f) }, layout, Sight(driving: true), Wide);
            Assert.IsFalse(hands.Stick.Held);
        }
    }
}
