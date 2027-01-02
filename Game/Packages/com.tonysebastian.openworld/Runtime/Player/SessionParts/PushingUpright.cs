using System;
using System.Collections;
using OpenWorld.Vehicles;
using UnityEngine;

namespace OpenWorld.Player
{
    /// <summary>He pushes a vehicle that lies on its side or roof back onto its wheels: steps up to it, hands on, and over it goes.</summary>
    public sealed class PushingUpright
    {
        const float PushSeconds = 2.8f;
        const float StepsUpIn = 0.35f;

        readonly Transform _him;
        readonly PlayerWalker _walker;
        readonly Action<Vector3, Vector3> _stand;

        /// <param name="stand">Puts him at a place, facing a way.</param>
        public PushingUpright(PlayerWalker walker, Action<Vector3, Vector3> stand)
        {
            _him = walker.transform;
            _walker = walker;
            _stand = stand;
        }

        public bool Goes { get; private set; }

        public IEnumerator Push(VehicleController vehicle)
        {
            Goes = true;
            _walker.Push(true);
            Vector3 from = VehicleRighting.PushFrom(vehicle);
            Vector3 start = _him.position;
            Vector3 stand = VehicleRighting.Stand(vehicle, from);
            for (float t = 0f; t < StepsUpIn; t += Time.deltaTime)
            {
                _stand(Vector3.Lerp(start, stand, t / StepsUpIn), -from);
                yield return null;
            }

            yield return VehicleRighting.Right(vehicle, PushSeconds, _stand);
            _walker.Push(false);
            Goes = false;
        }
    }
}
