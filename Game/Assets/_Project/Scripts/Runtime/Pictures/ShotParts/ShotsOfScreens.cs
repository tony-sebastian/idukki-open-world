using System.Collections;
using System.Linq;
using Idukki.UI;
using Idukki.World;
using OpenWorld.Cameras;
using OpenWorld.Player;
using UnityEngine;

namespace Idukki.Pictures
{
    /// <summary>What is laid over the picture: the large map with a way marked on it, the instruments after a hard knock, and every page of the menu.</summary>
    static class ShotsOfScreens
    {
        static readonly PauseMenu.Page[] Pages =
        {
            PauseMenu.Page.Pause,
            PauseMenu.Page.Graphics,
            PauseMenu.Page.Controls,
            PauseMenu.Page.Sound,
            PauseMenu.Page.ConfirmQuit,
            PauseMenu.Page.Closed,
        };

        public static IEnumerator TakeTheMap(Shots shots)
        {
            WorldMap map = WorldMap.Instance;
            if (!map)
            {
                yield break;
            }

            foreach (House house in House.All.Where(h => h.Price > 0))
            {
                map.Mark(house.transform.position);
            }

            map.Show(true);
            yield return shots.Take("map", 6);
            map.Show(false);
            yield return null;
        }

        public static IEnumerator TakeHimHurt(Shots shots, RoundOfTheGame round)
        {
            var health = Object.FindAnyObjectByType<PlayerHealth>();
            if (!health)
            {
                yield break;
            }

            if (round.Road)
            {
                round.Road.SetView(FollowCamera.View.Chase);
            }

            health.Damage(78f);
            yield return shots.Take("hud_hurt", 3);
            health.Restore();
        }

        public static IEnumerator TakeTheMenu(Shots shots)
        {
            var menu = Object.FindAnyObjectByType<PauseMenu>();
            if (!menu)
            {
                yield break;
            }

            foreach (PauseMenu.Page page in Pages)
            {
                menu.Show(page);
                yield return shots.Take("menu_" + page.ToString().ToLowerInvariant(), 4);
            }
        }
    }
}
