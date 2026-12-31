using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Idukki.Tests
{
    /// <summary>The painted ground is packed for the chip it goes to, and the game still asks it what lies under a foot (docs/PROBLEMS.md, P-0084).</summary>
    public sealed class PackedGroundTests
    {
        [TestCase(TextureFormat.BC7)]
        [TestCase(TextureFormat.ASTC_5x5)]
        public void ThePackedPaintCanStillBeRead(TextureFormat packed)
        {
            var ground = new TerrainData { alphamapResolution = 64 };
            var layers = new TerrainLayer[4];
            for (int k = 0; k < layers.Length; k++)
            {
                layers[k] = new TerrainLayer();
            }

            ground.terrainLayers = layers;
            var paint = new float[64, 64, 4];
            for (int z = 0; z < 64; z++)
            {
                for (int x = 0; x < 64; x++)
                {
                    paint[z, x, x < 32 ? 1 : 2] = 1f;
                }
            }

            ground.SetAlphamaps(0, 0, paint);
            foreach (Texture2D painted in ground.alphamapTextures)
            {
                EditorUtility.CompressTexture(painted, packed, TextureCompressionQuality.Normal);
            }

            float[,,] left = ground.GetAlphamaps(8, 30, 1, 1);
            float[,,] right = ground.GetAlphamaps(56, 30, 1, 1);
            Assert.Greater(left[0, 0, 1], 0.9f, "the second kind of ground on the left");
            Assert.Greater(right[0, 0, 2], 0.9f, "the third on the right");
            Object.DestroyImmediate(ground);
        }
    }
}
