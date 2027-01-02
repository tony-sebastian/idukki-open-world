using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Idukki.Tests
{
    /// <summary>Whatever has no material is drawn in glaring pink. Every jeep of the traffic was, for weeks (docs/PROBLEMS.md, P-0049).</summary>
    public sealed class PaintTests
    {
        [Test]
        public void NothingThatIsMadeLacksAMaterial()
        {
            const string made = "Assets/_Project/Generated";
            if (!AssetDatabase.IsValidFolder(made))
            {
                Assert.Ignore("the world is not imported");
            }

            var bare = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { made }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (Renderer part in prefab.GetComponentsInChildren<Renderer>(true))
                {
                    if (part is ParticleSystemRenderer)
                    {
                        continue;
                    }

                    if (part.sharedMaterials.Length == 0 || part.sharedMaterials.Any(m => !m))
                    {
                        bare.Add($"{prefab.name}/{part.name}");
                    }
                }
            }

            Assert.IsEmpty(bare, "parts without a material: " + string.Join(", ", bare.Take(20)));
        }

        /// <summary>Who sits in a bus or drives has no Person any more; nothing that needs one may stay on him (docs/PROBLEMS.md, P-0047).</summary>
        [Test]
        public void WhoeverFoldsHisMunduIsSomebody()
        {
            const string made = "Assets/_Project/Generated";
            if (!AssetDatabase.IsValidFolder(made))
            {
                Assert.Ignore("the world is not imported");
            }

            var nobody = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { made }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (Idukki.People.VillageMundu mundu in prefab.GetComponentsInChildren<Idukki.People.VillageMundu>(true))
                {
                    if (mundu.GetComponents<OpenWorld.People.Person>().Length != 1)
                    {
                        nobody.Add($"{prefab.name}/{mundu.name}");
                    }
                }
            }

            Assert.IsEmpty(nobody, "no Person, or two: " + string.Join(", ", nobody.Take(20)));
        }
    }
}
