using NUnit.Framework;
using OpenWorld.Rules.Water;

namespace OpenWorld.Tests
{
    /// <summary>How deep a fish swims (Rules/Water/FishDepth).</summary>
    public sealed class FishDepthTests
    {
        [Test]
        public void AFishIsKeptOffTheBedAndUnderTheSurface()
        {
            Assert.AreEqual(-2.82f, FishDepth.Kept(-5f, -3f, 0f), 1e-4f, "lifted off the bed");
            Assert.AreEqual(-0.22f, FishDepth.Kept(1f, -3f, 0f), 1e-4f, "kept under the surface");
            Assert.AreEqual(-1f, FishDepth.Kept(-1f, -3f, 0f), 1e-4f, "left where it is");
        }

        [Test]
        public void FleeingUpARisingBedAtFewPicturesASecondItNeverSwimsInTheMud()
        {
            float x = 0f;
            float y = -2.5f;
            float asked = 0f;
            float bed = -3f;
            for (int picture = 0; picture < 40; picture++) // 3.4 m/s, five pictures a second, a bank that rises one in two
            {
                float next = x + 3.4f * 0.2f;
                float below = bed;
                if (FishDepth.LooksAgain(next - asked, 0f))
                {
                    below = -3f + next * 0.5f;
                    asked = next;
                }

                if (FishDepth.TooShallow(below, 0f))
                {
                    asked = 1e6f; // turned back: it asks again at its next try
                    continue;
                }

                x = next;
                bed = below;
                y = FishDepth.Kept(y, bed, 0f);
                Assert.Greater(y - (-3f + x * 0.5f), 0.1f, $"over the bed at {x:0.0} m");
                Assert.Less(y, -0.1f, "under the surface");
            }

            Assert.Greater(x, 3f, "it did flee");
        }
    }
}
