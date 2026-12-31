using Idukki.Rules.Display;
using Idukki.Rules.Vehicles;
using NUnit.Framework;

namespace Idukki.Tests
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
            for (int i = 0; i < 600; i++) metres = MapSight.Ease(metres, 90f, 1f / 60f);
            Assert.AreEqual(MapSight.FarMetres, metres, 0.1f);
        }

        [Test]
        public void TheEdgeFlashesAtAKnockAndStaysOnlyWhileHeIsBadlyOff()
        {
            var edge = new HurtEdge();
            Assert.AreEqual(0f, edge.Step(0.016f, 1f));
            edge.Hit(20f);
            Assert.Greater(edge.Step(0.016f, 1f), 0.5f);
            for (int i = 0; i < 90; i++) edge.Step(0.016f, 1f);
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
            Assert.AreEqual("Sleep", Prompts.Words("Sleep", "T", true));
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
    }
}
