using System.Collections;
using System.Linq;
using OpenWorld.Cameras;
using OpenWorld.Player;
using OpenWorld.Vehicles;
using UnityEngine;

namespace Idukki.Pictures
{
    /// <summary>The auto rickshaw near the start: from behind with him in it, from the front, and from its seat.</summary>
    static class ShotsOfAnAuto
    {
        public static IEnumerator Take(Shots shots, RoundOfTheGame round)
        {
            VehicleController auto = VehicleController.All.LastOrDefault(v => v.name.Contains("start"));
            if (!auto || !round.Road || !round.He || !round.He.GetOut())
            {
                yield break;
            }

            Vector3 seat = auto.GetComponent<VehicleCabin>().SeatPoint;
            Vector3 door = new Vector3(auto.GetComponent<VehicleCabin>().DoorSide, -0.36f, seat.z);
            round.He.GetComponent<PlayerWalker>().Teleport(auto.transform.TransformPoint(door), auto.transform.eulerAngles.y);
            yield return null;
            yield return null;
            if (!round.He.GetIn())
            {
                yield break;
            }

            round.Road.SetView(FollowCamera.View.Chase);
            yield return shots.Take("player_auto", Shots.Settled);
            using (var lens = new Lens(round.Road))
            {
                lens.Look(auto.transform, new Vector3(-2.3f, 1.0f, 3.4f), new Vector3(0f, 0.45f, 0f), 40f);
                yield return shots.Take("player_auto_front", 4);
            }

            round.Road.SetView(FollowCamera.View.Driver);
            yield return shots.Take("player_auto_driver", Shots.Settled);
            round.Road.SetView(FollowCamera.View.Chase);
        }
    }
}
