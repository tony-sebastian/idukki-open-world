using System;
using System.Collections.Generic;
using NUnit.Framework;
using OpenWorld.Rules.Diagnostics;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Idukki.Tests.Editor
{
    /// <summary>The game's log: how much is written, how a line reads, what the frames came to and which old files go. Code tests, no engine.</summary>
    public sealed class DiagnosticsRulesTests
    {
        [Test]
        public void UntilReleaseEverythingIsWrittenAndAStartOptionTurnsItDown()
        {
            Assert.AreEqual(Detail.Full, LogDetail.Usual, "a log sent in now must say what happened");
            Assert.AreEqual(Detail.Quiet, LogDetail.From("quiet"));
            Assert.AreEqual(Detail.Normal, LogDetail.From("Normal"), "capital letters are forgiven");
            Assert.AreEqual(Detail.Full, LogDetail.From("full"));
            Assert.AreEqual(LogDetail.Usual, LogDetail.From(null), "no option: the usual");
            Assert.AreEqual(LogDetail.Usual, LogDetail.From("loud"), "a word it does not know: the usual, not silence");
        }

        [Test]
        public void EachLevelWritesEverythingTheOneBeforeItDoes()
        {
            Assert.IsTrue(LogDetail.Writes(Detail.Quiet, Detail.Quiet), "the start report and the errors are always written");
            Assert.IsFalse(LogDetail.Writes(Detail.Quiet, Detail.Normal));
            Assert.IsFalse(LogDetail.Writes(Detail.Quiet, Detail.Full));
            Assert.IsTrue(LogDetail.Writes(Detail.Normal, Detail.Normal));
            Assert.IsFalse(LogDetail.Writes(Detail.Normal, Detail.Full), "the pulse and the screen are full detail only");
            Assert.IsTrue(LogDetail.Writes(Detail.Full, Detail.Quiet));
            Assert.IsTrue(LogDetail.Writes(Detail.Full, Detail.Full));
        }

        [Test]
        public void ALineSaysWhenWhoAndWhatInOneShape()
        {
            Assert.AreEqual("IDUKKI 0012.34 menu: page Pause", LogLine.Of(12.344, "menu", "page Pause"));
            Assert.AreEqual("IDUKKI 3725.50 pulse: 60 fps", LogLine.Of(3725.5, "pulse", "60 fps"), "an hour in, the seconds still line up");
            StringAssert.StartsWith(LogLine.Mark + " ", LogLine.Of(0, "start", "x"), "every line of ours can be told from Unity's");
        }

        [Test]
        public void NumbersReadTheSameOnEveryPc()
        {
            var german = new System.Globalization.CultureInfo("de-DE");
            var before = System.Globalization.CultureInfo.CurrentCulture;
            System.Globalization.CultureInfo.CurrentCulture = german;
            try
            {
                Assert.AreEqual("16.7", LogLine.Number(16.666f), "a full stop, though this PC writes a comma");
                Assert.AreEqual("IDUKKI 0001.50 a: b", LogLine.Of(1.5, "a", "b"));
                Assert.AreEqual("2048 MB", LogLine.Megabytes(2048L * 1024 * 1024));
            }
            finally
            {
                System.Globalization.CultureInfo.CurrentCulture = before;
            }
        }

        [Test]
        public void ALongTextIsCutAndKeptOnOneLine()
        {
            Assert.AreEqual("", LogLine.Short(null));
            Assert.AreEqual("Press E to get in", LogLine.Short("Press E to get in"));
            Assert.AreEqual("two lines", LogLine.Short("two\nlines"));
            string cut = LogLine.Short(new string('a', 200));
            Assert.AreEqual(LogLine.LongestText + 3, cut.Length);
            StringAssert.EndsWith("...", cut);
        }

        [Test]
        public void TheTallyGivesFramesASecondTheWorstFrameAndTheSlowOnes()
        {
            var tally = new FrameTally();
            for (int i = 0; i < 59; i++)
            {
                tally.Add(1f / 60f);
            }

            tally.Add(0.12f);
            Assert.IsFalse(tally.Covers(5f));
            Assert.IsTrue(tally.Covers(1f));

            FrameSummary summary = tally.Take();
            Assert.AreEqual(60, summary.Frames);
            Assert.AreEqual(1, summary.Slow, "one hitch");
            Assert.AreEqual(120f, summary.WorstMilliseconds, 0.01f, "the hitch shows, though the average hides it");
            Assert.AreEqual(60f / (59f / 60f + 0.12f), summary.PerSecond, 0.01f);
            Assert.AreEqual(1000f / summary.PerSecond, summary.AverageMilliseconds, 0.01f);

            FrameSummary empty = tally.Take();
            Assert.AreEqual(0, empty.Frames, "taking starts the count again");
            Assert.AreEqual(0f, empty.PerSecond, "and nothing counted is no division by zero");
            Assert.AreEqual(0f, empty.AverageMilliseconds);
        }

        [Test]
        public void CountingAFrameAllocatesNothing()
        {
            var tally = new FrameTally();
            var wait = new Countdown(1000);
            Assert.That(
                () =>
                {
                    tally.Add(0.016f);
                    tally.Covers(5f);
                    wait.Tick();
                },
                Is.Not.AllocatingGCMemory()
            );
        }

        [Test]
        public void ACountdownSaysNowOnceAfterItsFrames()
        {
            var wait = new Countdown();
            Assert.IsFalse(wait.Running);
            Assert.IsFalse(wait.Tick(), "not started: never");

            wait.Start(3);
            Assert.IsFalse(wait.Tick());
            Assert.IsFalse(wait.Tick());
            Assert.IsFalse(wait.Tick());
            Assert.IsTrue(wait.Tick(), "three frames later");
            Assert.IsFalse(wait.Tick(), "and only once");
            Assert.IsFalse(wait.Running);
        }

        [Test]
        public void ACountdownStandsStillWhileItIsToldNotToCount()
        {
            var wait = new Countdown(1);
            for (int i = 0; i < 50; i++)
            {
                Assert.IsFalse(wait.Tick(false), "the ground is not there yet");
            }

            Assert.IsFalse(wait.Tick(true));
            Assert.IsTrue(wait.Tick(true));
        }

        [Test]
        public void StartedAgainACountdownBeginsAgain()
        {
            var wait = new Countdown(5);
            wait.Tick();
            wait.Start(1);
            Assert.IsFalse(wait.Tick());
            Assert.IsTrue(wait.Tick(), "the second menu's wait, not what was left of the first");
        }

        [Test]
        public void ARunsFileIsNamedByWhenItBegan()
        {
            Assert.AreEqual("idukki-20261230-130455.log", LogFiles.NameFor(new DateTime(2026, 12, 30, 13, 4, 55)));
            Assert.IsTrue(LogFiles.IsOurs("idukki-20261230-130455.log"));
            Assert.IsFalse(LogFiles.IsOurs("Player.log"));
            Assert.IsFalse(LogFiles.IsOurs("idukki-notes.txt"));
        }

        private static readonly string[] expected = new[]
        {
            "idukki-20261201-090000.log",
            "idukki-20261202-090000.log",
            "idukki-20261203-090000.log",
        };

        [Test]
        public void OnlyTheNewestRunsAreKeptAndNothingElseIsTouched()
        {
            var names = new List<string> { "notes.txt", "Player.log" };
            for (int day = 1; day <= 13; day++)
            {
                names.Add(LogFiles.NameFor(new DateTime(2026, 12, day, 9, 0, 0)));
            }

            names.Reverse();

            List<string> go = LogFiles.TooMany(names);
            CollectionAssert.AreEqual(expected, go, "the three oldest of thirteen");
            Assert.IsEmpty(LogFiles.TooMany(names.GetRange(0, 5)), "fewer than are kept: nothing goes");
            Assert.AreEqual(13, LogFiles.TooMany(names, 0).Count, "and never a file that is not ours");
        }
    }
}
