using Idukki.Rules.Home;
using NUnit.Framework;
using OpenWorld.Rules.Vehicles;

namespace Idukki.Tests
{
    /// <summary>Getting in, and the last safe place (Rules/Vehicles/Boarding, Rules/Home/SafeGround).</summary>
    public sealed class BoardingTests
    {
        [Test]
        public void WhatTheVehicleBesideHimOffers()
        {
            Assert.AreEqual(AtTheDoor.GetIn, Boarding.Offer(true, false, true));
            Assert.AreEqual(AtTheDoor.SetUpright, Boarding.Offer(true, true, true));
            Assert.AreEqual(AtTheDoor.Nothing, Boarding.Offer(false, false, true), "it burns");
            Assert.AreEqual(AtTheDoor.Nothing, Boarding.Offer(true, false, false), "he is climbing");
        }

        [Test]
        public void NobodyGetsIntoOneThatGoesBy()
        {
            Assert.IsTrue(Boarding.GoesBy(20f));
            Assert.IsFalse(Boarding.GoesBy(5f));
        }

        [Test]
        public void HeStandsAtTheDoorOrBesideAnyPartOfOneThatRolledOver()
        {
            Assert.IsTrue(Boarding.InReach(2.4f, false));
            Assert.IsFalse(Boarding.InReach(2.4f, true));
            Assert.IsTrue(Boarding.InReach(1.5f, true));
        }

        [Test]
        public void ThePlaceIsRememberedOnceASecondAndOnlyWhereAllIsWell()
        {
            var ground = new SafeGround();
            Assert.IsTrue(ground.Remembers(true, false, 0.02f));
            Assert.IsFalse(ground.Remembers(true, false, 0.5f));
            Assert.IsFalse(ground.Remembers(false, false, 0.6f), "he is in the air");
            Assert.IsFalse(ground.Remembers(true, true, 0.1f), "he lies there");
            Assert.IsTrue(ground.Remembers(true, false, 0.02f), "as soon as he stands again");
            Assert.IsFalse(SafeGround.OnFoot(true, 1.2f), "in the river");
            Assert.IsFalse(SafeGround.AtTheWheel(true, 0.5f), "on its side");
        }
    }
}
