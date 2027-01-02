using NUnit.Framework;
using OpenWorld.Rules.Picture;
using OpenWorld.Rules.World;

namespace OpenWorld.Tests
{
    /// <summary>When the water shows a mirror of the world (Rules/World/Mirroring).</summary>
    public sealed class MirroringTests
    {
        [Test]
        public void TheLowLevelsMirrorTheSkyAloneAndTheHighOnesSharper()
        {
            Assert.AreEqual(0f, Mirror(0));
            Assert.AreEqual(0f, Mirror(1));
            Assert.Greater(Mirror(2), 0f);
            Assert.Greater(Mirror(3), Mirror(2));
            Assert.Greater(Mirror(4), Mirror(3));
            Assert.LessOrEqual(Mirror(4), 1f);
        }

        static float Mirror(int level) => PictureLevel.Of(level, false).Mirror;

        [Test]
        public void ItIsDrawnNearWaterOnlyAndFadesInWithoutAJump()
        {
            Assert.AreEqual(1f, Mirroring.Strength(0f, 1.7f), 1e-4f, "at the bank");
            Assert.AreEqual(0f, Mirroring.Strength(Mirroring.Reach, 1.7f), "far off");
            float before = 0f;
            for (float d = Mirroring.Reach; d >= 0f; d -= 1f)
            {
                float now = Mirroring.Strength(d, 1.7f);
                Assert.That(now - before, Is.InRange(0f, 0.05f), $"at {d} m");
                before = now;
            }
        }

        [Test]
        public void ABrookShowsItsBedOnlyCloseByAndARiverFromAfar()
        {
            Assert.IsTrue(Mirroring.ShowsWhatLiesUnderIt(10f, 1f), "beside a brook");
            Assert.IsFalse(Mirroring.ShowsWhatLiesUnderIt(80f, 1f), "a brook across the field");
            Assert.IsTrue(Mirroring.ShowsWhatLiesUnderIt(80f, 5f), "the river across the field");
        }

        [Test]
        public void RoadsMirrorWhatStandsByThemOnlyWhenWet()
        {
            Assert.IsFalse(Mirroring.OnTheRoads(0f));
            Assert.IsTrue(Mirroring.OnTheRoads(1f));
        }

        [Test]
        public void APhoneNeverDrawsWhatOnlyAComputerCanPayFor()
        {
            for (int level = 0; level < 5; level++)
            {
                PictureLevel phone = PictureLevel.Of(level, true);
                Assert.AreEqual(0, phone.WetRoads, $"screen reflections, level {level}");
                Assert.AreEqual(0, phone.AirLight, $"light in the air, level {level}");
                Assert.AreEqual(0f, phone.Blur, $"blur, level {level}");
                Assert.LessOrEqual(phone.MirrorSteps, 8, $"steps of a brook's mirror, level {level}");
            }
        }

        [Test]
        public void FewerClumpsOfGrassGrowWiderAndCoverTheGround()
        {
            PictureLevel all = PictureLevel.Of(4, false);
            Assert.AreEqual(1f, all.GrassShare);
            Assert.AreEqual(0f, all.GrassWider, 1e-6f, "all of it, as it was made");
            foreach (PictureLevel level in new[] { PictureLevel.Of(2, false), PictureLevel.Of(3, true), PictureLevel.Of(4, true) })
            {
                float covers = level.GrassShare * (1f + level.GrassWider) * (1f + level.GrassWider);
                Assert.AreEqual(1f, covers, 0.01f);
            }

            Assert.AreEqual(0f, PictureLevel.Of(0, false).GrassWider, "none");
        }

        [Test]
        public void SlowPicturesAreNotBlurredMore()
        {
            PictureLevel high = PictureLevel.Of(3, false);
            Assert.AreEqual(high.Blur, high.BlurOver(1f / 60f), 1e-4f);
            Assert.AreEqual(high.Blur * 0.5f, high.BlurOver(1f / 30f), 1e-3f, "half the share of a picture that is twice as long");
            Assert.Less(high.BlurOver(1f), 0.01f);
        }

        [Test]
        public void UnderWaterThereIsNoMirror()
        {
            Assert.AreEqual(0f, Mirroring.Strength(0f, -0.5f));
            Assert.AreEqual(0f, Mirroring.Strength(0f, 0f));
        }

        [Test]
        public void ASwimmersMirrorIsNotCutAtTheSurface()
        {
            Assert.IsFalse(Mirroring.CutsAtTheSurface(0.15f), "his eye is at the water");
            Assert.IsTrue(Mirroring.CutsAtTheSurface(1.6f), "standing beside it");
        }
    }
}
