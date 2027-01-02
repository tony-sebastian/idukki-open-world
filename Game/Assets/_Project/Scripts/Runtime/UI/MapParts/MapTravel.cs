using System.Collections;
using System.Globalization;
using Idukki.Diagnostics;
using Idukki.Player;
using OpenWorld.Core;
using OpenWorld.Vehicles;
using OpenWorld.World;
using UnityEngine;

namespace Idukki.UI
{
    /// <summary>
    /// Takes him to the place he pressed on the large map, onto the ground there, and with him the vehicle he drives (the owner, 2027-01-01). The screen is
    /// dark on the way: the square he goes to may have to be loaded first.
    /// </summary>
    public sealed class MapTravel : MonoBehaviour
    {
        const float High = 1500f;
        const float RoomForHim = 0.35f;
        const float RoomForAVehicle = 2.2f;

        /// <summary>Whether he is on his way.</summary>
        public bool Going { get; private set; }

        public static MapTravel Make() =>
            FindAnyObjectByType<MapTravel>() is { } there && there ? there : new GameObject("Map Travel").AddComponent<MapTravel>();

        /// <summary>Whether there is ground to be set down on.</summary>
        public static bool Can(Vector3 at) => WorldStreamer.Instance && WorldStreamer.Instance.Exists(at);

        public void Go(Vector3 at)
        {
            if (!Going && PlayerSession.Instance && Can(at))
            {
                StartCoroutine(Travel(at));
            }
        }

        IEnumerator Travel(Vector3 at)
        {
            Going = true;
            GameLog.Say("teleport", "to " + at.ToString("0", CultureInfo.InvariantCulture) + " | " + Pulse.Player());
            WorldMap.Instance.Clear();
            WorldMap.Instance.Show(false);
            yield return PlayerSession.Instance.GetComponent<HomeLife>().InTheDark(SetDown(at));
            Going = false;
        }

        static IEnumerator SetDown(Vector3 at)
        {
            PlayerSession player = PlayerSession.Instance;
            VehicleController with = player.Vehicle;
            float heading = player.transform.eulerAngles.y;
            do
            {
                player.StandAt(new Vector3(at.x, High, at.z), heading); // held there, or he would fall until the ground has come
                yield return null;
            } while (!WorldStreamer.Instance.IsLoaded(at));

            Physics.SyncTransforms();
            Vector3 feet = FreeGround.Near(at, with ? RoomForAVehicle : RoomForHim);
            player.StandAt(feet, heading);
            if (with)
            {
                with.Teleport(feet + Vector3.up, Quaternion.Euler(0f, heading, 0f));
                player.GetInto(with);
            }

            GameLog.Say("teleport", "set down at " + feet.ToString("0.0", CultureInfo.InvariantCulture));
        }
    }
}
