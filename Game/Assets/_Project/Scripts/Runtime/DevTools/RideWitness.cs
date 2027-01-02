using System.Linq;
using Idukki.Player;
using OpenWorld.Player;
using OpenWorld.Rendering;
using OpenWorld.Rules.Diagnostics;
using OpenWorld.Vehicles;
using OpenWorld.World;
using UnityEngine;

namespace Idukki.DevTools
{
    /// <summary>Tells a recording where the player is and what he does.</summary>
    sealed class RideWitness
    {
        readonly MapNames _names = Object.FindAnyObjectByType<MapNames>();

        public RideScene Scene()
        {
            PlayerSession he = PlayerSession.Instance;
            Vector3 at = he.transform.position;
            VehicleController vehicle = he.Vehicle;
            var walker = he.GetComponent<PlayerWalker>();
            Vector3 goes = walker.Velocity;
            float speed = vehicle ? vehicle.SpeedKmh : new Vector2(goes.x, goes.z).magnitude * 3.6f;
            return new RideScene(
                Near(at),
                Mathf.RoundToInt(at.x),
                Mathf.RoundToInt(at.z),
                RideScene.Word(vehicle ? vehicle.name : null, walker.Now.ToString(), walker.Running, speed),
                speed,
                QualityLevels.NameOf(QualityLevels.Instance.Current),
                Sky(),
                !Outside.GroundIsThere
            );
        }

        static string Sky()
        {
            string hour = Daylight.Instance ? RideRecord.Clock(Daylight.Instance.Hour * 60f) : "no clock";
            return Weather.Instance ? $"{hour} {Weather.Instance.Now}" : hour;
        }

        string Near(Vector3 at)
        {
            if (!_names || _names.Entries.Length == 0)
            {
                return "no name near";
            }

            var flat = new Vector2(at.x, at.z);
            return _names.Entries.OrderBy(e => (e.At - flat).sqrMagnitude).First().Name;
        }
    }
}
