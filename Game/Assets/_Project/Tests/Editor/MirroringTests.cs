using Idukki.Rules.Picture;
using Idukki.Rules.World;
using NUnit.Framework;

namespace Idukki.Tests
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
