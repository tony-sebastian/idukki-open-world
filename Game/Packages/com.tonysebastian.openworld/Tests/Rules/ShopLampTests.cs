using System.Linq;
using NUnit.Framework;
using OpenWorld.Rules.World;

namespace OpenWorld.Tests.Editor
{
    /// <summary>Which lamp hangs in a shop. Code tests, no engine.</summary>
    public sealed class ShopLampTests
    {
        static int Of(LampKind kind, bool town) => Enumerable.Range(0, 100).Count(n => ShopLamp.Of(n, town) == kind);

        [Test]
        public void VillagesKeepTheOldBulbsAndTownsHaveTheNewOnes()
        {
            Assert.Greater(Of(LampKind.Bulb, false), Of(LampKind.Bulb, true) * 3);
            Assert.Greater(Of(LampKind.Led, true), Of(LampKind.Led, false) * 2);
            foreach (LampKind kind in new[] { LampKind.Bulb, LampKind.Spiral, LampKind.Tube, LampKind.Led })
            {
                Assert.Greater(Of(kind, true), 0, $"{kind} in a town");
                Assert.Greater(Of(kind, false), 0, $"{kind} in a village");
            }
        }

        [Test]
        public void AnOldBulbIsYellowAndWeakerThanATube()
        {
            Assert.Greater(ShopLamp.Colour(LampKind.Bulb).X, ShopLamp.Colour(LampKind.Bulb).Z * 2f);
            Assert.GreaterOrEqual(ShopLamp.Colour(LampKind.Tube).Z, ShopLamp.Colour(LampKind.Tube).X);
            Assert.Less(ShopLamp.Strength(LampKind.Bulb), ShopLamp.Strength(LampKind.Tube));
        }
    }
}
