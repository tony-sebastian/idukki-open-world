using OpenWorld.Core;
using UnityEngine;

namespace OpenWorld.People
{
    /// <summary>The player, as somebody of the village meets him.</summary>
    static class ThePlayer
    {
        /// <summary>Whether he has come up to a place on foot, and which way he stands from it, along the ground.</summary>
        public static bool ComesUpTo(Vector3 place, float within, out Vector3 way)
        {
            way = Vector3.zero;
            if (Him.Here is not { } he)
            {
                return false;
            }

            way = he.At - place;
            way.y = 0f;
            return he.OnFoot && way.magnitude < within;
        }
    }
}
