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

        [Test]
        public void TheKailiGoesOverSoftlyFromLegToLeg()
        {
            string path = WorldBuild.Gen + "/Characters/PF_Person_Man_Mundu.prefab";
            SkinnedMeshRenderer cloth = AssetDatabase
                .LoadAssetAtPath<GameObject>(path)
                .GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .First(r => r.name == "MunduDown");
            Mesh mesh = cloth.sharedMesh;
            Vector3[] at = mesh.vertices.Select(cloth.transform.TransformPoint).ToArray();
            BoneWeight[] weights = mesh.boneWeights;
            int[] between = Enumerable
                .Range(0, at.Length)
                .Where(i => at[i].y < 0.2f && at[i].z > 0.08f && Mathf.Abs(at[i].x) is > 0.06f and < 0.09f)
                .ToArray();
            Assert.IsNotEmpty(between);
            Assert.Less(between.Max(i => weights[i].weight0), 0.93f, "no point between the legs in front belongs to one leg alone");
        }
    }
}
