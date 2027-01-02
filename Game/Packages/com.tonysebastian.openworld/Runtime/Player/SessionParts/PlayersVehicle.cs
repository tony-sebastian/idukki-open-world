using System;
using OpenWorld.Cameras;
using OpenWorld.Vehicles;
using OpenWorld.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OpenWorld.Player
{
    /// <summary>The vehicle that is the player's now: its body, its controls, its seat and the camera that follows it.</summary>
    public sealed class PlayersVehicle
    {
        static readonly Vector3 DefaultSeat = new Vector3(0.36f, 0.2f, -0.2f);

        readonly GameObject _player;
        readonly FollowCamera _camera;
        readonly Action _moved;
        VehicleInput _input;
        VehicleCabin _cabin;

        /// <param name="moved">Told when the vehicle has been put somewhere else: that was no crash.</param>
        public PlayersVehicle(GameObject player, FollowCamera camera, Action moved)
        {
            _player = player;
            _camera = camera;
            _moved = moved;
        }

        public VehicleController It { get; private set; }

        public Rigidbody Body { get; private set; }

        public Vector3 Seat => _cabin ? _cabin.SeatPoint : DefaultSeat;

        public float DoorSide => _cabin ? _cabin.DoorSide : VehicleDoors.UsualSide;

        public Vector3 SeatInTheWorld => It.transform.TransformPoint(Seat);

        /// <summary>A little over the ground outside his door: how deep the water is, is asked there.</summary>
        public Vector3 AtTheDoor => It.transform.TransformPoint(new Vector3(DoorSide, 1.2f, Seat.z));

        public float Heading => It.transform.eulerAngles.y;

        /// <summary>There is one, it does not burn, and it is no wreck.</summary>
        public static bool Usable(VehicleController v)
        {
            if (!v)
            {
                return false;
            }

            return !v.TryGetComponent(out VehicleDamage damage) || !(damage.Wrecked || damage.OnFire);
        }

        /// <summary>Makes a vehicle his. Whoever was driving it gets out on the far side; the one he had before is left standing.</summary>
        public void Take(VehicleController vehicle)
        {
            if (!vehicle)
            {
                return;
            }

            if (vehicle.TryGetComponent(out TrafficDriver other) && other.enabled)
            {
                other.GiveUp();
            }

            if (vehicle == It)
            {
                return;
            }

            Leave();
            Answers(false);
            It = vehicle;
            Body = vehicle.GetComponent<Rigidbody>();
            _input = vehicle.GetComponent<VehicleInput>();
            _cabin = vehicle.GetComponent<VehicleCabin>();
            BringAlong(vehicle);
            vehicle.Repositioned += _moved;
            if (_camera)
            {
                _camera.SetTarget(vehicle.transform);
            }
        }

        /// <summary>Hears no more of the vehicle.</summary>
        public void Leave()
        {
            if (It)
            {
                It.Repositioned -= _moved;
            }
        }

        /// <summary>Whether it answers his hands.</summary>
        public void Answers(bool hands)
        {
            if (_input)
            {
                _input.enabled = hands;
            }
        }

        /// <summary>He leapt off it: it goes on without him.</summary>
        public void GoesOnAlone()
        {
            if (_input)
            {
                _input.LeftRolling();
            }
        }

        // A vehicle that stood in a square of the world goes with him when he leaves it.
        void BringAlong(VehicleController vehicle)
        {
            if (vehicle.gameObject.scene == _player.scene || !Application.isPlaying)
            {
                return;
            }

            if (WorldStreamer.Instance)
            {
                WorldStreamer.Instance.Took(vehicle);
            }

            vehicle.transform.SetParent(null, true);
            SceneManager.MoveGameObjectToScene(vehicle.gameObject, _player.scene);
        }
    }
}
