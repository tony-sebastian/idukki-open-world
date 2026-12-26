using UnityEngine;

namespace Idukki.World
{
    /// <summary>A named real-world location (junction, hamlet, shop) placed by the world importer.</summary>
    public sealed class WorldPlace : MonoBehaviour
    {
        public string DisplayName;
        public string Kind;
    }
}
