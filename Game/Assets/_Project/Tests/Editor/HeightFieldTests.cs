using Idukki.Editor.World;
using NUnit.Framework;
using UnityEngine;

namespace Idukki.Tests
{
    /// <summary>Code tests for the terrain carving that roads, rivers and building pads rely on.</summary>
    public sealed class HeightFieldTests
    {
        static HeightField Slope(int res = 65, float size = 64f)       // 1 m cells, ground rising 1 m per metre towards +X
        {
            var h = new float[res, res]; for (int z = 0; z < res; z++) for (int x = 0; x < res; x++) h[z, x] = x * (size / (res - 1));
            return new HeightField(h, size, size);
        }

        [Test] public void SampleInterpolatesBetweenCells() => Assert.AreEqual(10.5f, Slope().Sample(new Vector2(10.5f, 20f)), 0.01f);

        [Test] public void StampFlattensInsideItsRadius()
        {
            HeightField hf = Slope(); hf.BeginCarve(); hf.Stamp(new Vector2(32f, 32f), 5f, 4f, 6f); hf.EndCarve(false);
            Assert.AreEqual(5f, hf.Sample(new Vector2(32f, 32f)), 0.01f); Assert.AreEqual(5f, hf.Sample(new Vector2(34f, 33f)), 0.05f);
        }

        [Test] public void StampLeavesGroundBeyondItsFalloffUntouched()
        {
            HeightField hf = Slope(); hf.BeginCarve(); hf.Stamp(new Vector2(32f, 32f), 5f, 4f, 6f); hf.EndCarve(false);
            Assert.AreEqual(50f, hf.Sample(new Vector2(50f, 32f)), 0.01f);
        }

        [Test] public void LowerOnlyNeverRaisesGround()        // a river channel must not build a wall on its downhill side
        {
            HeightField hf = Slope(); var before = (float[,])hf.H.Clone(); hf.BeginCarve(); hf.Stamp(new Vector2(32f, 32f), 30f, 4f, 6f); hf.EndCarve(true);
            for (int z = 0; z < hf.Res; z++) for (int x = 0; x < hf.Res; x++) Assert.LessOrEqual(hf.H[z, x], before[z, x] + 1e-4f);
        }

        [Test] public void RaiseOnlyNeverLowersGround()        // a bank must not dig into the uphill side
        {
            HeightField hf = Slope(); var before = (float[,])hf.H.Clone(); hf.BeginCarve(); hf.Stamp(new Vector2(32f, 32f), 30f, 4f, 6f); hf.EndCarve(false, true);
            for (int z = 0; z < hf.Res; z++) for (int x = 0; x < hf.Res; x++) Assert.GreaterOrEqual(hf.H[z, x], before[z, x] - 1e-4f);
        }

        [Test] public void SlopeIsMeasuredInDegrees() => Assert.AreEqual(45f, Slope().SlopeDegrees(new Vector2(30f, 30f)), 0.5f);

        [Test] public void ProximityGridReportsDistanceToNearestStamp()
        {
            var grid = new ProximityGrid(100f, 100f, 100); grid.Stamp(new Vector2(50f, 50f), 30f);
            Assert.AreEqual(10f, grid.Distance(new Vector2(60f, 50f)), 1.5f); Assert.AreEqual(float.MaxValue, grid.Distance(new Vector2(95f, 95f)));
        }
    }
}
