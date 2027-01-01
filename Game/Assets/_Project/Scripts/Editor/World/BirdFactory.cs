using System.Collections.Generic;
using Idukki.Nature;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// The birds seen in the sky, each made from the one flying-bird model (Tools/blender/make_bird.py) by size and colour: against
    /// the sky a bird is its span, its wing-beat and a patch or two of colour. Sizes are the species' usual wingspans.
    /// </summary>
    public static partial class BirdFactory
    {
        const string Dir = "Assets/_Project/Art/Animals/Bird/";

        public static List<BirdLife.Kind> CreateAll(string gen) => new Kinds(gen).Run();

        static string[] Slots(GameObject model)
        {
            Material[] src = model.GetComponentInChildren<MeshRenderer>().sharedMaterials;
            var names = new string[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                names[i] = src[i] ? src[i].name : "Body";
            }

            return names;
        }
    }
}
