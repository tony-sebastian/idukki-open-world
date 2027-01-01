using Idukki.Editor.Art;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Idukki.Tests.Editor
{
    /// <summary>Lamps glow (P-0118).</summary>
    public sealed class ShineTests
    {
        const string File = "Assets/_Project/ShineTest.mat";

        [TearDown]
        public void Clean() => AssetDatabase.DeleteAsset(File);

        // Unity looks a material over when its file is read, and used to take the glow away there without a word.
        [Test]
        public void WhatIsMadeToShineStillShinesWhenItsFileIsReadAgain()
        {
            var lamp = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            MaterialLibrary.Shines(lamp, Color.black); // as a lamp is by day
            AssetDatabase.CreateAsset(lamp, File);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(File, ImportAssetOptions.ForceUpdate);
            Assert.IsTrue(AssetDatabase.LoadAssetAtPath<Material>(File).IsKeywordEnabled("_EMISSION"));
        }
    }
}
