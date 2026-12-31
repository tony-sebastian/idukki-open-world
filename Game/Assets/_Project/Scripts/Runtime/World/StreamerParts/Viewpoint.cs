using Idukki.DevTools;
using Idukki.Player;
using UnityEngine;

namespace Idukki.World
{
    /// <summary>The place the world is wanted round: the player, or the eye that flies about in god mode.</summary>
    static class Viewpoint
    {
        public static Vector3 Now()
        {
            Camera eye = Camera.main;
            if (eye && eye.TryGetComponent(out GodMode god) && god.Active)
            {
                return eye.transform.position;
            }

            if (PlayerSession.Instance)
            {
                return PlayerSession.Instance.transform.position;
            }

            return eye ? eye.transform.position : Vector3.zero;
        }
    }
}
