using Idukki.Player;
using UnityEngine;

namespace Idukki.People
{
    /// <summary>The player, as somebody of the village meets him.</summary>
    static class ThePlayer
    {
        /// <summary>Whether he has come up to a place on foot, and which way he stands from it, along the ground.</summary>
        public static bool ComesUpTo(Vector3 place, float within, out Vector3 way)
        {
            way = Vector3.zero;
            PlayerSession player = PlayerSession.Instance;
            if (!player)
            {
                return false;
            }

            way = player.transform.position - place;
            way.y = 0f;
            return player.Current == PlayerSession.Mode.OnFoot && way.magnitude < within;
        }
    }
}
