using System;
using System.Collections;
using Idukki.Player;
using OpenWorld.Cameras;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Idukki.Pictures
{
    /// <summary>His house, where the game begins; then the jeep on the road in every view, and him at its wheel through the windscreen.</summary>
    static class ShotsOfDriving
    {
        public static IEnumerator Take(Shots shots, RoundOfTheGame round)
        {
            yield return shots.Take("start", 4 * Shots.Settled);
            GameObject road = GameObject.Find("Road Start");
            if (round.He && round.He.FirstVehicle && road)
            {
                round.He.GetInto(round.He.FirstVehicle);
                round.He.FirstVehicle.Teleport(road.transform.position, road.transform.rotation);
            }

            if (!round.Road)
            {
                yield break;
            }

            foreach (FollowCamera.View view in Enum.GetValues(typeof(FollowCamera.View)))
            {
                round.Road.SetView(view);
                yield return shots.Take("player_" + view.ToString().ToLowerInvariant(), Shots.Settled);
            }
        }

        public static IEnumerator TakeTheDriver(Shots shots, RoundOfTheGame round)
        {
            var driver = Object.FindAnyObjectByType<PlayerBody>();
            if (!driver || !round.Road)
            {
                yield break;
            }

            round.Road.SetView(FollowCamera.View.Chase);
            yield return null;
            using var lens = new Lens(round.Road);
            lens.Look(driver.transform, new Vector3(-1.6f, 1.25f, 3.4f), new Vector3(0f, 0.85f, 0f), 40f);
            yield return shots.Take("player_front", 4);
        }
    }
}
