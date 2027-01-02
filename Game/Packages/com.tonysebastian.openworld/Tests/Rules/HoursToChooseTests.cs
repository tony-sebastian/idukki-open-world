using System.Linq;
using NUnit.Framework;
using OpenWorld.Rules.World;

namespace OpenWorld.Tests.Editor
{
    /// <summary>The hours of the settings. Code tests, no engine.</summary>
    public sealed class HoursToChooseTests
    {
        [Test]
        public void ThereIsOneForEveryThirdHourRoundTheClock()
        {
            Assert.AreEqual(8, HoursToChoose.All.Count);
            CollectionAssert.AreEquivalent(Enumerable.Range(0, 8).Select(i => i * 3f), HoursToChoose.All);
            CollectionAssert.AreEqual(
                new[] { "6 am", "9 am", "12 noon", "3 pm", "6 pm", "9 pm", "12 midnight", "3 am" },
                HoursToChoose.All.Select(HoursToChoose.Word)
            );
        }

        [Test]
        public void TheNearestIsFoundRoundMidnightToo()
        {
            Assert.AreEqual("12 midnight", HoursToChoose.Word(HoursToChoose.All[HoursToChoose.Nearest(23.5f)]));
            Assert.AreEqual("12 midnight", HoursToChoose.Word(HoursToChoose.All[HoursToChoose.Nearest(1f)]));
            Assert.AreEqual("9 am", HoursToChoose.Word(HoursToChoose.All[HoursToChoose.Nearest(9.6f)]));
        }
    }
}
