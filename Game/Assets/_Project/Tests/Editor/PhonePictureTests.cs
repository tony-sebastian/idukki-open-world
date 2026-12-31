using NUnit.Framework;
using UnityEditor;
using UnityEngine.Rendering.Universal;

namespace Idukki.Tests
{
    /// <summary>What a phone's build must hold, and what only shows itself on a phone when it is missing.</summary>
    public sealed class PhonePictureTests
    {
        [Test]
        public void TheShadersVersionsForGoingOverFromTreeToTreeStayInAPhonesBuild()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            Assert.IsTrue(
                pipeline.enableLODCrossFade,
                "without them every tree is drawn by itself: 43 000 draws on the owner's phone (P-0067)"
            );
        }
    }
}
