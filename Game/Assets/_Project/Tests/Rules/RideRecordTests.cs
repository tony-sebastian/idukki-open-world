using System;
using System.Linq;
using NUnit.Framework;
using OpenWorld.Rules.Diagnostics;

namespace Idukki.Tests.Editor
{
    /// <summary>A recorded ride: what its report says. Code tests, no engine.</summary>
    public sealed class RideRecordTests
    {
        static RideSecond Second(int at, int frames, float worst, string place = "Kailasam", float chip = 10f, string without = null)
        {
            var scene = new RideScene(place, 10, 20, "walks", 5f, "High", "9:30 Clear", false);
            return new RideSecond(at, scene, frames, worst, new PictureCost(500_000, 300, 1000f / frames, chip), 0.5f, without);
        }

        static string Report(RideRecord ride) => string.Join("\n", ride.Lines());

        [Test]
        public void TheWorstMomentIsShownWithWhatHappenedJustBeforeIt()
        {
            var ride = new RideRecord(30f);
            for (int i = 0; i < 20; i++)
            {
                ride.Add(Second(i, 30, i == 12 ? 240f : 34f));
            }

            ride.Note(2f, "pressed Jump");
            ride.Note(11f, "teleport: to Nedumkandam");
            string[] lines = ride.Lines().ToArray();
            int head = Array.FindIndex(lines, l => l.StartsWith("The worst moments", StringComparison.Ordinal));
            StringAssert.Contains("0:12 30 fps, longest 240 ms", lines[head + 1]);
            StringAssert.Contains("teleport: to Nedumkandam", lines[head + 2]);
            StringAssert.DoesNotContain("Jump", lines[head + 2] + lines[head + 3], "ten seconds earlier is no cause");
        }

        [Test]
        public void TheSlowestPlaceStandsFirst()
        {
            var ride = new RideRecord(30f);
            ride.Add(Second(0, 60, 17f, "the river"));
            ride.Add(Second(1, 22, 60f, "the market"));
            string report = Report(ride);
            int market = report.IndexOf("the market: 22.0 fps", StringComparison.Ordinal);
            Assert.Less(market, report.IndexOf("the river: 60.0 fps", StringComparison.Ordinal));
            Assert.GreaterOrEqual(market, 0);
            StringAssert.Contains("Seconds under 30 pictures: 1 of 2", report);
            StringAssert.Contains("(felt as a hitch): 1", report);
        }

        [Test]
        public void APartCostsTheSecondBeforeLessTheSecondWithoutIt()
        {
            var ride = new RideRecord(30f);
            ride.Add(Second(0, 30, 34f, chip: 20f));
            ride.Add(Second(1, 50, 400f, chip: 14f, without: "shadows"));
            ride.Add(Second(2, 30, 500f, chip: 20f, without: ""));
            string report = Report(ride);
            StringAssert.Contains(
                "shadows: 0 k triangles, 0 draws, 13.3 ms (game 0.0, handing over 0.0, chip 6.0) (tried 1 times)",
                report
            );
            StringAssert.Contains("(felt as a hitch): 0", report, "what the trial itself does to the game is not the game's fault");
            StringAssert.Contains("[without shadows]", report);
            StringAssert.Contains("[put back]", report);
        }

        [Test]
        public void ADraftGoesOnWhereTheLastOneEnded()
        {
            var ride = new RideRecord(30f);
            ride.Note(0.5f, "pressed Jump");
            ride.Add(Second(0, 30, 34f));
            int had = ride.Seconds;
            ride.Add(Second(1, 31, 34f));
            ride.Note(1.5f, "pressed Talk");
            string[] rest = ride.Everything(had).ToArray();
            Assert.AreEqual(2, rest.Length);
            StringAssert.Contains("31 fps", rest[0]);
            StringAssert.Contains("pressed Talk", rest[1]);
        }

        [Test]
        public void ARecordingStoppedAtOnceStillReads()
        {
            StringAssert.Contains("Recorded: 0:00 of play, 0 events", Report(new RideRecord(30f)));
        }

        [Test]
        public void EveryPartHasItsTurnAndTheGameIsLeftAloneBetween()
        {
            int[] parts = Enumerable.Range(0, 60).Select(s => RideTrials.Part(s, 3)).ToArray();
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 0, 1, 2, 0, 1, 2 }, parts.Where(p => p >= 0));
            Assert.AreEqual(9, Enumerable.Range(0, 60).Count(RideTrials.PutsBack), "each is put back once");
            Assert.IsTrue(Enumerable.Range(0, 60).All(s => RideTrials.Part(s, 0) < 0), "switched off: nothing is left out");
        }

        [Test]
        public void WhatHeDoesIsOneWord()
        {
            Assert.AreEqual("drives Jeep", RideScene.Word("Jeep", "Walking", false, 40f));
            Assert.AreEqual("swimming", RideScene.Word(null, "Swimming", false, 2f));
            Assert.AreEqual("stands", RideScene.Word(null, "Walking", false, 0.1f));
            Assert.AreEqual("walks", RideScene.Word(null, "Walking", false, 5f));
            Assert.AreEqual("runs", RideScene.Word(null, "Walking", true, 15f));
        }

        [Test]
        public void ThePulseIsNotInTheRecording()
        {
            Assert.IsTrue(RideRecord.Keeps("teleport"));
            Assert.IsFalse(RideRecord.Keeps("pulse"));
        }
    }
}
