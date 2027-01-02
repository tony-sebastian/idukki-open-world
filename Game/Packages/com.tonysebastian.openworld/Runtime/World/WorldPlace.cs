using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>A named real-world location (junction, hamlet, shop) placed by the world importer.</summary>
    public sealed class WorldPlace : MonoBehaviour
    {
        public string DisplayName;
        public string Kind;

        /// <summary>The name of the place nearest to a spot.</summary>
        public static string NameNear(Vector3 at)
        {
            string name = "";
            float least = float.MaxValue;
            foreach (WorldPlace place in FindObjectsByType<WorldPlace>())
            {
                float far = (place.transform.position - at).sqrMagnitude;
                if (far >= least)
                {
                    continue;
                }

                least = far;
                name = place.DisplayName;
            }

            return name;
        }
    }
}
