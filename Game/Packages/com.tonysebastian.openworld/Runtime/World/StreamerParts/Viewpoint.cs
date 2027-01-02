using OpenWorld.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>The place the world is wanted round: the player, or the eye that flies about in god mode.</summary>
    public static partial class Viewpoint
    {
        /// <summary>The eye that flies about by itself; none: he is where he is.</summary>
        [AutoStaticsCleanup]
        public static Transform Flies { get; set; }

        public static Vector3 Now()
        {
            if (Flies)
            {
                return Flies.position;
            }

            if (Him.Here != null)
            {
                return Him.Here.At;
            }

            Camera eye = Camera.main;
            return eye ? eye.transform.position : Vector3.zero;
        }
    }
}
