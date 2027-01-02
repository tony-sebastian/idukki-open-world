using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Lets somebody's parts go over to simpler shapes as he gets smaller on the screen (Unity's Mesh LOD). The player is always drawn whole, for he is always
    /// near; whoever is made from him has to be told otherwise (P-0091, P-0097).
    /// </summary>
    static class SimplerFarOff
    {
        /// <summary>One step finer than Unity would choose: people walk right up to them, and their clothes lie in layers (P-0071).</summary>
        public const float ForVillagers = -1f;

        /// <summary>Coarser: they sit behind a windscreen or in the dark of a bus.</summary>
        public const float InAVehicle = 1f;

        public static void Let(GameObject person, float bias)
        {
            foreach (SkinnedMeshRenderer part in person.GetComponentsInChildren<SkinnedMeshRenderer>(true)) // also what he does not have on just now
            {
                part.forceMeshLod = -1;
                part.meshLodSelectionBias = bias;
            }
        }

        /// <summary>Takes away what nobody can see on somebody who sits in a vehicle: what he wears under his mundu.</summary>
        public static void WithoutInnerwear(GameObject person)
        {
            foreach (SkinnedMeshRenderer part in person.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (part.name == "Boxer")
                {
                    part.enabled = false;
                }
            }
        }
    }
}
