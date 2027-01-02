using System.Collections;
using System.Linq;
using NUnit.Framework;
using OpenWorld.World;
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

            int trees = FarForest.NearCells.Sum(c => c.To - c.From);
            Debug.Log($"IDUKKI_TREES {trees} in {FarForest.NearCells.Count} cells near him");
            Assert.AreEqual(forests.Sum(f => f.CellsNear), FarForest.NearCells.Count);
            Assert.That(trees, Is.InRange(50, 20000), "one by one");
            Vector3 eye = Camera.main.transform.position;
            Assert.IsTrue(
                FarForest.NearCells.Any(c =>
                    (PlaceOf(c.Ground, c.From) - new Vector2(eye.x, eye.z)).magnitude < 2f * OpenWorld.Rules.World.TreeCells.Side
                ),
                "those of the place where he stands are among them"
            );
        }

        static Vector2 PlaceOf(Terrain ground, int tree)
        {
            Vector3 at =
                ground.transform.position + Vector3.Scale(ground.terrainData.GetTreeInstance(tree).position, ground.terrainData.size);
            return new Vector2(at.x, at.z);
        }
    }
}
