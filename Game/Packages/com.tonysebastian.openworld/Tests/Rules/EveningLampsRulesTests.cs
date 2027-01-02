using NUnit.Framework;
using OpenWorld.Rules.World;

namespace OpenWorld.Tests.Editor
{
    /// <summary>The lamps of the evening that give real light: code tests, no engine.</summary>
    public sealed class EveningLampsRulesTests
    {
        [Test]
        public void NoneBurnByDayAndMoreOnAStrongerMachine()
        {
            Assert.AreEqual(0, EveningLamps.Wanted(0f, 4));
            Assert.AreEqual(0, EveningLamps.Wanted(EveningLamps.DarkEnough, 4));
            Assert.Greater(EveningLamps.Wanted(0.5f, 0), 0);
            Assert.Greater(EveningLamps.Wanted(0.5f, 4), EveningLamps.Wanted(0.5f, 0));
            Assert.AreEqual(EveningLamps.Wanted(1f, 4), EveningLamps.Wanted(1f, 7), "a level it does not know is the highest");
            Assert.GreaterOrEqual(EveningLamps.MostMade, EveningLamps.Wanted(1f, 4) + 4, "room for the ones still fading");
        }

        [Test]
        public void AStreetLampIsPickedBeforeAShopAtTheSameDistance()
        {
            Assert.AreEqual(40f, EveningLamps.CountsAs(40f, false));
            Assert.Greater(EveningLamps.CountsAs(40f, true), EveningLamps.CountsAs(40f, false));
            Assert.Less(
                EveningLamps.CountsAs(30f, true),
                EveningLamps.CountsAs(40f, false),
                "but a shop that is clearly nearer comes first"
            );
        }

        [Test]
        public void ALightComesUpWhereItIsWantedAndGoesDownWhereItIsNot()
        {
            float up = 0f;
            for (int i = 0; i < 10; i++)
            {
                up = EveningLamps.Up(up, true, 0.02f);
            }

            Assert.AreEqual(0.5f, up, 0.001f, "half way after a fifth of a second");
            for (int i = 0; i < 100; i++)
            {
                up = EveningLamps.Up(up, true, 0.02f);
            }

            Assert.AreEqual(1f, up);
            for (int i = 0; i < 100; i++)
            {
                up = EveningLamps.Up(up, false, 0.02f);
            }

            Assert.AreEqual(0f, up);
        }

        [Test]
        public void ItBurnsByTheDarkAndFadesOutTowardTheEdgeOfItsReach()
        {
            float near = EveningLamps.Strength(true, 1f, 1f, 20f);
            Assert.AreEqual(0f, EveningLamps.Strength(true, 0f, 1f, 20f), "not by day");
            Assert.AreEqual(0f, EveningLamps.Strength(true, 1f, 0f, 20f), "not before it has come up");
            Assert.AreEqual(near * 0.5f, EveningLamps.Strength(true, 0.5f, 1f, 20f), 0.001f);
            Assert.AreEqual(
                near,
                EveningLamps.Strength(true, 1f, 1f, EveningLamps.Reach * 0.7f),
                0.001f,
                "full until seven tenths of its reach"
            );
            Assert.Less(EveningLamps.Strength(true, 1f, 1f, EveningLamps.Reach * 0.9f), near * 0.5f);
            Assert.AreEqual(0f, EveningLamps.Strength(true, 1f, 1f, EveningLamps.Reach));
            Assert.Greater(near, EveningLamps.Strength(false, 1f, 1f, 20f) * 5f, "a street lamp is far brighter than a shop's light");
            Assert.Greater(EveningLamps.Strength(false, 1f, 1f, 20f), EveningLamps.Faintest);
        }
    }
}
