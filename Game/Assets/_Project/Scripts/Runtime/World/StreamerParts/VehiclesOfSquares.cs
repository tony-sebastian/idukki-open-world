using System.Collections.Generic;
using System.Linq;
using Idukki.Vehicles;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Idukki.World
{
    /// <summary>
    /// The vehicles that come and go with the squares of the world. One he has driven is moved out of its square and stays in the world for good
    /// (PlayerSession.Take). The square's file still holds it, so each time the square came back it brought the same vehicle again: a second auto standing
    /// inside
    /// the first. Every vehicle is therefore known by its place in the square's file, and one that was taken is left out when the square is loaded again.
    /// </summary>
    sealed class VehiclesOfSquares
    {
        readonly HashSet<VehicleController> _waiting = new HashSet<VehicleController>();
        readonly Dictionary<VehicleController, string> _from = new Dictionary<VehicleController, string>();
        readonly HashSet<string> _taken = new HashSet<string>();

        /// <summary>This one now goes where the player goes: its square will not bring it again.</summary>
        public void Took(VehicleController vehicle)
        {
            if (vehicle && _from.Remove(vehicle, out string key))
            {
                _taken.Add(key);
            }
        }

        /// <summary>A square has come.</summary>
        public void CameWith(Scene square)
        {
            foreach (VehicleController gone in _from.Keys.Where(v => !v).ToArray())
            {
                _from.Remove(gone);
            }

            int n = 0;
            foreach (
                VehicleController v in square.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<VehicleController>(true))
            )
            {
                string key = square.name + "/" + n++;
                if (_taken.Contains(key))
                {
                    LeaveOut(v);
                }
                else
                {
                    _from[v] = key;
                }
            }
        }

        /// <summary>One left where the ground is no longer loaded waits there instead of falling through the world.</summary>
        public void Keep(VehicleController v, bool groundIsThere)
        {
            if (!v || groundIsThere != _waiting.Contains(v))
            {
                return;
            }

            var body = v.GetComponent<Rigidbody>();
            if (_waiting.Remove(v))
            {
                body.isKinematic = false;
                return;
            }

            if (body.isKinematic)
            {
                return;
            }

            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
            _waiting.Add(v);
        }

        static void LeaveOut(VehicleController v)
        {
            v.gameObject.SetActive(false);
            Object.Destroy(v.gameObject);
        }
    }
}
