using System.Linq;
using Idukki.Editor.Art;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>A tree of the town is none of the forest's: it has no card there to go over to, and stays itself however far off one is.</summary>
    static class TownTree
    {
        public static void StaysItself(GameObject tree)
        {
            foreach (MeshRenderer part in tree.GetComponentsInChildren<MeshRenderer>())
            {
                part.sharedMaterials = part.sharedMaterials.Select(Own).ToArray();
            }
        }

        static Material Own(Material of)
        {
            var own = new Material(of);
            own.SetFloat("_Stays", 1f);
            return MaterialLibrary.Save(own, of.name + "_Town");
        }
    }
}
