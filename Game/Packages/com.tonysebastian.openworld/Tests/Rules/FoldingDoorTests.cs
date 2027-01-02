using NUnit.Framework;
using OpenWorld.Rules.Vehicles;

namespace OpenWorld.Tests.Editor
{
    /// <summary>The door of a bus. Code tests, no engine.</summary>
    public sealed class FoldingDoorTests
    {
        static void Run(FoldingDoor door, bool wanted, float kmh, float seconds)
        {
            for (float t = 0f; t < seconds; t += 0.1f)
            {
                door.Step(wanted, kmh, 0.1f);
            }
        }

        [Test]
        public void ItOpensAtTheStopAndShutsWhenTheBusGoes()
        {
            var door = new FoldingDoor();
            Run(door, true, 0f, 2f);
            Assert.AreEqual(1f, door.Open, 0.01f);
            Run(door, true, 8f, 2f);
            Assert.Zero(door.Open, "no bus drives with its door open");
        }

        [Test]
        public void StandingInTrafficItStaysShut()
        {
            var door = new FoldingDoor();
            Run(door, false, 0f, 3f);
            Assert.Zero(door.Open);
        }

        [Test]
        public void ItFoldsIntoTheBusAndItsFreeEdgeStaysInTheDoorway()
        {
            var door = new FoldingDoor();
            for (int i = 0; i < 20; i++)
            {
                door.Step(true, 0f, 0.1f);
                double first = door.Degrees * System.Math.PI / 180;
                double second = (door.Degrees + door.SecondDegrees) * System.Math.PI / 180;
                Assert.LessOrEqual(door.Degrees, 0f, "into the bus");
                Assert.AreEqual(
                    0.0,
                    System.Math.Sin(first) + System.Math.Sin(second),
                    0.001,
                    "two leaves of one width: the edge is in line"
                );
            }

            Assert.AreEqual(-FoldingDoor.Widest, door.Degrees, 0.1f);
        }
    }
}
