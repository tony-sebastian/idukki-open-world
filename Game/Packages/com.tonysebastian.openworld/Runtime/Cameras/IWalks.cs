using UnityEngine;

namespace OpenWorld.Cameras
{
    /// <summary>What the camera behind him, or in his head, has to know of his walk.</summary>
    public interface IWalks
    {
        Vector3 Velocity { get; }
        bool Running { get; }
        bool Grounded { get; }

        /// <summary>Metres walked so far: his head sways with his steps.</summary>
        float Distance { get; }

        /// <summary>Of his eyes over the ground.</summary>
        float EyeHeight { get; }
    }
}
