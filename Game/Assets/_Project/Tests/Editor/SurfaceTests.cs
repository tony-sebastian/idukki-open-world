using System.Linq;
using Idukki.Editor.Art;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Idukki.Tests
{
    /// <summary>What a surface gives back of the light (P-0083): coal some 4%, fresh snow some 85%, everything else lies between.</summary>
    public sealed class SurfaceTests
    {
        [Test]
        public void EveryPhotographedSurfaceIsAsBrightAsARealOne()
        {
            Material[] stuffs = AssetDatabase
                .FindAssets("t:Material", new[] { "Assets/_Project/Generated/Materials" })
                .Select(g => AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(m => m.HasProperty("_BaseMap") && m.HasProperty("_BaseColor"))
                .Where(m => AssetDatabase.GetAssetPath(m.GetTexture("_BaseMap")).Contains("/ThirdParty/PolyHaven/"))
                .ToArray();
            if (stuffs.Length == 0)
            {
                Assert.Ignore("the world was not imported");
            }

            foreach (Material m in stuffs)
            {
                Color seen = PictureColour.Mean(m.GetTexture("_BaseMap"), new Rect(0f, 0f, 1f, 1f)) * m.GetColor("_BaseColor").linear;
                float light = 0.21f * seen.r + 0.72f * seen.g + 0.07f * seen.b;
                Assert.That(light, Is.InRange(0.04f, 0.85f), m.name);
            }
        }
    }
}
