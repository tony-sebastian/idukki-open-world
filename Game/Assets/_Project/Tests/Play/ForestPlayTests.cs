using System.Collections;
using System.Linq;
using Idukki.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Idukki.Tests.Play
{
    public sealed partial class DrivingPlayTests
    {
        /// <summary>
        /// The engine goes through every tree of a terrain in each picture, whatever the tree distance: the owner's phone took 38
        /// milliseconds for it (P-0074).
        /// </summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator OnlyTheTreesNearHimAreHandedToTheEngine()
        {
            yield return OnFoot();
            yield return Settled();
            yield return Seconds(0.5f);
            FarForest[] forests = Object.FindObjectsByType<FarForest>();
            Assert.IsNotEmpty(forests);
            foreach (FarForest forest in forests)
            {
                Assert.AreEqual(0f, forest.transform.parent.GetComponent<Terrain>().treeDistance, "the ground itself draws no trees");
            }

            Terrain[] drawing = Terrain.activeTerrains.Where(t => t.treeDistance > 0f && t.terrainData.treeInstanceCount > 0).ToArray();
            int trees = drawing.Sum(t => t.terrainData.treeInstanceCount);
            Debug.Log($"IDUKKI_TREES {trees} in {drawing.Length} cells near him");
            Assert.AreEqual(forests.Sum(f => f.CellsNear), drawing.Length);
            Assert.That(trees, Is.InRange(50, 20000), "one by one");
            Vector3 eye = Camera.main.transform.position;
            Assert.IsTrue(
                drawing.Any(t =>
                    new Bounds(t.transform.position + t.terrainData.size * 0.5f, t.terrainData.size + Vector3.up * 2000f).Contains(eye)
                ),
                "those of the place where he stands are among them"
            );
        }
    }
}
