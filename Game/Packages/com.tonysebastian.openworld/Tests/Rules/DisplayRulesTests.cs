using System.Numerics;
using NUnit.Framework;
using OpenWorld.Rules.Display;
using OpenWorld.Rules.Vehicles;
using OpenWorld.Rules.World;

namespace OpenWorld.Tests
{
    /// <summary>What lies over the picture while he plays (Rules/Display).</summary>
    public sealed class DisplayRulesTests
    {
        [Test]
        public void TheSmallMapShowsMoreGroundTheFasterHeGoes()
        {
            Assert.AreEqual(MapSight.NearMetres, MapSight.Metres(0f));
            Assert.AreEqual(MapSight.FarMetres, MapSight.Metres(MapSight.FarAtKmh));
            Assert.AreEqual(MapSight.FarMetres, MapSight.Metres(300f));
            float metres = MapSight.NearMetres;
            for (int i = 0; i < 600; i++)
            {
                metres = MapSight.Ease(metres, 90f, 1f / 60f);
            }

            Assert.AreEqual(MapSight.FarMetres, metres, 0.1f);
        }

        [Test]
        public void TheEdgeFlashesAtAKnockAndStaysOnlyWhileHeIsBadlyOff()
        {
            var edge = new HurtEdge();
            Assert.AreEqual(0f, edge.Step(0.016f, 1f));
            edge.Hit(20f);
            Assert.Greater(edge.Step(0.016f, 1f), 0.5f);
            for (int i = 0; i < 90; i++)
            {
                edge.Step(0.016f, 1f);
            }

            Assert.AreEqual(0f, edge.Step(0.016f, 1f));
            Assert.Greater(edge.Step(0.016f, 0.1f), 0.2f);
        }

        [Test]
        public void WhatHeCanDoIsSaidWithItsKey()
        {
            Assert.AreEqual(Offer.Nothing, Prompts.What(false, false, false));
            Assert.AreEqual(Offer.GetIn, Prompts.What(true, true, false));
            Assert.AreEqual(Offer.Right, Prompts.What(false, true, true));
            Assert.AreEqual(Offer.GetInOrTalk, Prompts.What(true, false, true));
            Assert.AreEqual("E   Get in          T   Talk", Prompts.Words(Offer.GetInOrTalk, "E", "T", false));
            Assert.AreEqual("T   Sleep", Prompts.Words("Sleep", "T", false));
            Assert.AreEqual("", Prompts.Words("", "T", false));
        }

        [Test]
        public void OnAPhoneNoKeyIsEverNamed([Values] Offer offer)
        {
            Assert.AreEqual("", Prompts.Words(offer, "E", "T", true));
            Assert.AreEqual("", Prompts.Words("Sleep", "T", true), "on a phone the button says it");
        }

        [Test]
        public void TheWorstThatIsWrongWithAVehicleIsSaid()
        {
            Assert.AreEqual(EngineLook.Whole, EngineReport.Of(Condition.Full, false, false).Look);
            Assert.AreEqual("Damaged", EngineReport.Of(80f, false, false).Words);
            Assert.AreEqual(EngineLook.Worn, EngineReport.Of(Condition.Smokes - 1f, false, false).Look);
            Assert.AreEqual("Engine failing", EngineReport.Of(Condition.Fails - 1f, false, false).Words);
            Assert.AreEqual("On fire: get out", EngineReport.Of(10f, true, false).Words);
            Assert.AreEqual("Wrecked", EngineReport.Of(0f, true, true).Words);
        }

        static MapSheet Sheet()
        {
            var sheet = new MapSheet(new Vector2(4000f, 4000f), 0.5f);
            sheet.Fit(new Vector2(1000f, 500f));
            return sheet;
        }

        [Test]
        public void WhatLiesUnderTheHandStaysThereAsTheMapGrows()
        {
            MapSheet sheet = Sheet();
            var hand = new Vector2(700f, 120f);
            Vector2 under = sheet.ToSheet(hand);
            sheet.Grow(2f, hand);
            Assert.AreEqual(1f, sheet.Zoom, 0.001f);
            Assert.Less(Vector2.Distance(hand, sheet.ToWindow(under)), 0.5f);
        }

        [Test]
        public void TwoFingersKeepWhatLiesUnderThem()
        {
            MapSheet sheet = Sheet();
            Vector2 one = new Vector2(400f, 250f);
            Vector2 other = new Vector2(600f, 250f);
            Vector2 underOne = sheet.ToSheet(one);
            Vector2 underOther = sheet.ToSheet(other);
            var apart = new Vector2(200f, 250f);
            sheet.Pinch(one, apart, other);
            Assert.AreEqual(1f, sheet.Zoom, 0.01f, "twice as far apart, twice as large");
            Assert.Less(Vector2.Distance(apart, sheet.ToWindow(underOne)), 1f);
            Assert.Less(Vector2.Distance(other, sheet.ToWindow(underOther)), 1f);
        }

        [Test]
        public void TheMapAlwaysFillsItsWindow()
        {
            MapSheet sheet = Sheet();
            sheet.Slide(new Vector2(99999f, -99999f));
            Assert.AreEqual(0f, sheet.ToSheet(Vector2.Zero).X, 0.5f);
            Assert.AreEqual(4000f, sheet.ToSheet(sheet.Window).Y, 0.5f);
            sheet.Grow(0.0001f, sheet.Window * 0.5f);
            Assert.AreEqual(0.25f, sheet.Zoom, 0.001f);
        }

        [Test]
        public void ANameGivesWayAndAnImportantPlaceKeepsItsMark()
        {
            var room = new MapNamesRoom();
            var window = new Vector2(1000f, 500f);
            var at = new Vector2(500f, 250f);
            room.Begin();
            Assert.AreEqual((true, true), room.Ask(MapMark.Spot, 10, at, 1f, 0f, window));
            Assert.AreEqual((true, true), room.Ask(MapMark.Spot, 10, at, 1f, 0f, window), "his house is never left out");
            Assert.AreEqual((true, false), room.Ask(MapMark.Important, 10, at, 1f, 0f, window));
            Assert.AreEqual((false, false), room.Ask(MapMark.Road, 10, at, 1f, 0f, window));
            Assert.AreEqual((true, true), room.Ask(MapMark.Road, 10, new Vector2(100f, 100f), 1f, 0f, window));
            Assert.AreEqual((false, false), room.Ask(MapMark.Road, 10, new Vector2(900f, 100f), 0.2f, 0.5f, window), "only from a zoom on");
            Assert.AreEqual((true, false), room.Ask(MapMark.Spot, 0, at, 1f, 0f, window), "no name");
        }

        private static readonly float[] collection = new[] { 100f, 200f, 500f, 1000f, 2000f, 5000f };

        [Test]
        public void TheScaleIsARoundLengthThatFits([Values(0.05f, 0.2f, 0.7f, 3f)] float zoom)
        {
            float metres = MapScale.Metres(zoom);
            CollectionAssert.Contains(collection, metres);
            Assert.LessOrEqual(metres * zoom, 300f);
            Assert.AreEqual("2 km", MapScale.Words(2000f));
        }

        [Test]
        public void TheWayIsKeptUpAsHeGoes()
        {
            Assert.AreEqual(WayNews.Reached, MarkedWay.Judge(10f, 3, 2f));
            Assert.AreEqual(WayNews.Same, MarkedWay.Judge(500f, 2, 5f));
            Assert.AreEqual(WayNews.Shorter, MarkedWay.Judge(500f, 9, 5f));
            Assert.AreEqual(WayNews.Lost, MarkedWay.Judge(500f, 9, 90f));
            Assert.AreEqual(WayNews.Lost, MarkedWay.Judge(500f, -1, float.MaxValue));
        }

        [Test]
        public void TheButtonToGoThereStandsByItsMarkAndInsideTheWindow()
        {
            var window = new Vector2(1000f, 600f);
            var button = new Vector2(250f, 88f);
            Assert.AreEqual(new Vector2(375f, 190f), BesideAMark.Place(new Vector2(500f, 300f), button, window), "over the mark");
            Assert.Greater(BesideAMark.Place(new Vector2(500f, 20f), button, window).Y, 20f, "under it, at the upper edge");
            foreach (float x in new[] { 0f, 500f, 1000f })
            {
                foreach (float y in new[] { 0f, 300f, 600f })
                {
                    Vector2 at = BesideAMark.Place(new Vector2(x, y), button, window);
                    Assert.That(at.X, Is.InRange(0f, window.X - button.X), $"mark at {x}, {y}");
                    Assert.That(at.Y, Is.InRange(0f, window.Y - button.Y), $"mark at {x}, {y}");
                }
            }

            Assert.IsTrue(BesideAMark.IsSeen(new Vector2(10f, 10f), window));
            Assert.IsFalse(BesideAMark.IsSeen(new Vector2(-5f, 10f), window), "the map was dragged on");
        }

        [Test]
        public void TheMapsHelpNamesNoWheelOnAPhone()
        {
            StringAssert.DoesNotContain("Wheel", MapHelp.Words("M", true));
            StringAssert.Contains("M to close", MapHelp.Words("M", false));
        }

        [Test]
        public void TheLevelsAreToldInTheWordsOfTheDevice()
        {
            for (int choice = -1; choice < 5; choice++)
            {
                StringAssert.DoesNotContain("PC", QualityWords.Note(choice, true));
            }

            Assert.AreEqual("Gaming PC", QualityWords.Note(3, false));
            Assert.AreEqual("measuring the frame rate", QualityWords.Rate(0f));
            Assert.AreEqual("1 frame a second", QualityWords.Rate(1.2f));
            StringAssert.StartsWith("Auto is using High", QualityWords.Status(true, "High", 58f));
            StringAssert.StartsWith("High: 58 frames a second", QualityWords.Status(false, "High", 58f));
        }
    }
}
