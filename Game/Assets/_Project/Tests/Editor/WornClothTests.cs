using System.Linq;
using Idukki.Editor.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Idukki.Tests
{
    /// <summary>Cloth is seen from both sides, and its inner side is no grey film (P-0103).</summary>
    public sealed class WornClothTests
    {
        [Test]
        public void NoClothThatIsSeenFromInsideMirrorsTheSky()
        {
            string[] wrong = AssetDatabase
                .FindAssets("PF_Person_ t:Prefab", new[] { WorldBuild.Gen + "/Characters" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<GameObject>)
                .SelectMany(p => p.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                .Where(r =>
                    r.name.StartsWith("Mundu", System.StringComparison.Ordinal)
                    || r.name.StartsWith("Clothes", System.StringComparison.Ordinal)
                )
                .SelectMany(r => r.sharedMaterials)
                .Where(m => m && m.HasProperty("_Cull") && m.GetFloat("_Cull") == 0f)
                .Where(m => !m.IsKeywordEnabled("_SPECULAR_SETUP") || m.GetFloat("_Smoothness") > 0f)
                .Select(m => m.name)
                .Distinct()
                .ToArray();
            Assert.IsEmpty(wrong);
        }
    }
}
