using Idukki.UI;
using NUnit.Framework;
using OpenWorld.Player;
using UnityEngine;

namespace Idukki.Tests
{
    /// <summary>The arithmetic behind the HUD: where things fall on the map, and what an impact costs.</summary>
    public sealed class HudTests
    {
        static readonly Vector2 Size = new Vector2(3000f, 2000f);

        [Test]
        public void TheSouthWestCornerOfTheWorldIsTheBottomLeftOfTheMap() =>
            Assert.AreEqual(new Vector2(0f, 2000f), MapProjection.ToMap(Vector3.zero, Size));

        [Test]
        public void GoingNorthMovesUpTheMap() =>
            Assert.Less(MapProjection.ToMap(new Vector3(100f, 0f, 900f), Size).y, MapProjection.ToMap(new Vector3(100f, 0f, 100f), Size).y);

        [Test]
        public void GoingEastMovesRightOnTheMap() =>
            Assert.Greater(
                MapProjection.ToMap(new Vector3(900f, 50f, 100f), Size).x,
                MapProjection.ToMap(new Vector3(100f, 50f, 100f), Size).x
            );

        [Test]
        public void HeadingsFollowTheCompass()
        {
            Assert.AreEqual(0f, MapProjection.Heading(Vector3.forward), 0.01f);
            Assert.AreEqual(90f, MapProjection.Heading(Vector3.right), 0.01f);
            Assert.AreEqual(180f, MapProjection.Heading(Vector3.back), 0.01f);
            Assert.AreEqual(270f, MapProjection.Heading(Vector3.left), 0.01f);
        }

        [Test]
        public void NorthIsAtTheTopOnlyWhenLookingNorth()
        {
            Vector2 top = MapProjection.OnRim(0f, 0f, 100f);
            Assert.AreEqual(0f, top.x, 0.01f);
            Assert.AreEqual(-100f, top.y, 0.01f);
            Vector2 whenFacingEast = MapProjection.OnRim(0f, 90f, 100f);
            Assert.AreEqual(-100f, whenFacingEast.x, 0.01f);
            Assert.AreEqual(0f, whenFacingEast.y, 0.01f); // north is to the left
        }

        [Test]
        public void OrdinaryDrivingDoesNotHurt() // hard braking and cornering stay near 1 g: about 1 m/s in a tenth of a second
        {
            Assert.AreEqual(0f, PlayerHealth.DamageForImpact(1f));
            Assert.AreEqual(0f, PlayerHealth.DamageForImpact(3f));
        }

        [Test]
        public void ATownSpeedCrashHurtsAndAHighwayCrashKills()
        {
            float at50 = PlayerHealth.DamageForImpact(50f / 3.6f);
            float at100 = PlayerHealth.DamageForImpact(100f / 3.6f);
            Assert.That(at50, Is.InRange(30f, 60f));
            Assert.GreaterOrEqual(at100, PlayerHealth.Max);
        }

        [Test]
        public void AStepDownIsHarmlessAndAHighFallIsNot() // landing speed is the square root of 2 x 9.81 x height
        {
            float Landing(float metres) => Mathf.Sqrt(2f * 9.81f * metres);
            Assert.AreEqual(0f, PlayerHealth.DamageForFall(Landing(0.42f)), "the player's own jump");
            Assert.AreEqual(0f, PlayerHealth.DamageForFall(Landing(1.5f)), "a wall you can sit on");
            Assert.That(PlayerHealth.DamageForFall(Landing(4f)), Is.InRange(10f, 45f), "a first-floor fall hurts");
            Assert.GreaterOrEqual(PlayerHealth.DamageForFall(Landing(16f)), PlayerHealth.Max, "a five-storey fall kills");
        }

        [Test]
        public void HealthFallsRecoversAndKnocksOut()
        {
            var go = new GameObject("test player");
            go.AddComponent<Rigidbody>();
            var health = go.AddComponent<PlayerHealth>();
            float lost = 0f;
            health.Damaged += a => lost += a;
            health.Damage(30f);
            Assert.AreEqual(70f, health.Current, 0.01f);
            Assert.AreEqual(30f, lost, 0.01f);
            Assert.IsFalse(health.IsDown);
            health.Damage(500f);
            Assert.AreEqual(0f, health.Current);
            Assert.IsTrue(health.IsDown);
            health.Damage(10f);
            Assert.AreEqual(530f, lost, 0.01f, "no more damage while knocked out");
            health.Restore();
            Assert.AreEqual(PlayerHealth.Max, health.Current);
            Assert.IsFalse(health.IsDown);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void TextureCoordinatesAreKeptWhole()
        {
            // Half precision makes streaks of the tarmac a few kilometres from the corner of the world.
            StringAssert.Contains(
                "VertexChannelCompressionMask: 4038",
                System.IO.File.ReadAllText("ProjectSettings/ProjectSettings.asset"),
                "TexCoord0 (16) must stay out of vertex compression"
            );
        }

        [Test]
        public void EverybodyWhoMustBeNamedIsInTheCredits()
        {
            string page = System.IO.File.ReadAllText("Assets/_Project/UI/Menu/Credits.txt");
            foreach (
                string name in new[]
                {
                    "Tony Sebastian",
                    "Caleb Thomas",
                    "Copernicus",
                    "ESA WorldCover",
                    "kalhan",
                    "Ian Mason",
                    "Carnegie Mellon",
                }
            )
            {
                StringAssert.Contains(name, page);
            }

            foreach (
                System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(
                    System.IO.File.ReadAllText("Assets/_Project/Audio/Nature/Birds/bird_sources.json"),
                    "observations/|\"recordist\": \"\\(c\\) ([A-Za-z .]+?),"
                )
            )
            {
                if (m.Groups[1].Success)
                {
                    StringAssert.Contains(m.Groups[1].Value.Trim(), page);
                }
            }
        }
    }
}
