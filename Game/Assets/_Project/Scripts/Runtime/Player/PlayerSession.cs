using Idukki.Cameras;
using Idukki.Controls;
using Idukki.Core;
using Idukki.Vehicles;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>
    /// Where the player is: at the wheel or on foot. It owns getting in and out, hands the cameras and controls to whichever applies,
    /// tells the player's health what the body is going through, and puts the player back somewhere safe after a knock-out. This
    /// object's position is always the player's position, in a vehicle or out of it.
    /// </summary>
    [RequireComponent(typeof(PlayerWalker), typeof(PlayerHealth), typeof(CharacterController))]
    public sealed class PlayerSession : MonoBehaviour
    {
        public enum Mode { Driving, OnFoot }

        const float ReachMetres = 2.6f;

        [SerializeField] VehicleController _vehicle;
        [SerializeField] FollowCamera _followCamera;
        [SerializeField] OnFootCamera _footCamera;

        public static PlayerSession Instance { get; private set; }
        public Mode Current { get; private set; } = Mode.Driving;
        /// <summary>The vehicle the player is driving; null on foot.</summary>
        public VehicleController Vehicle => Current == Mode.Driving ? _vehicle : null;
        /// <summary>On foot: the vehicle whose door is within reach, the nearest if there are several; otherwise null.</summary>
        public VehicleController Nearby { get; private set; }
        /// <summary>True when the player is on foot and close enough to a vehicle to get in.</summary>
        public bool CanGetIn => Current == Mode.OnFoot && !_righting && _walker.Now == Doing.Walking && FindNearby() && !VehicleRighting.Overturned(Nearby) && Usable(Nearby);
        /// <summary>True when the vehicle within reach lies on its side or roof and can be pushed back onto its wheels.</summary>
        public bool CanRight => Current == Mode.OnFoot && !_righting && FindNearby() && VehicleRighting.Overturned(Nearby) && Usable(Nearby);
        // Not while it burns, and not once it is a wreck.
        static bool Usable(VehicleController v) => !v.TryGetComponent(out VehicleDamage damage) || (!damage.Wrecked && !damage.OnFire);
        /// <summary>True while the player is pushing a vehicle over.</summary>
        public bool Righting => _righting;
        public bool CanGetOut => Current == Mode.Driving && _vehicle && Rules.Vehicles.Alighting.Can(_vehicle.SpeedKmh, WaterAround.Depth(_vehicle.transform.TransformPoint(new Vector3(DoorSide, 1.2f, Seat.z))));

        PlayerWalker _walker; PlayerHealth _health; CharacterController _body; GameControls _controls; Rigidbody _vehicleBody; VehicleInput _vehicleInput; VehicleCabin _cabin;
        bool _suspended, _righting; float _safeTimer; Vector3 _safePosition; float _safeHeading; bool _hasSafe;

        public void Configure(VehicleController vehicle, FollowCamera followCamera, OnFootCamera footCamera) { _vehicle = vehicle; _followCamera = followCamera; _footCamera = footCamera; }

        /// <summary>The vehicle he had at the start of the game: his own.</summary>
        public VehicleController FirstVehicle { get; private set; }

        void Awake()
        {
            FirstVehicle = _vehicle;
            Instance = this; _walker = GetComponent<PlayerWalker>(); _health = GetComponent<PlayerHealth>(); _body = GetComponent<CharacterController>(); _controls = GameControls.Instance;
            VehicleController first = _vehicle; _vehicle = null; Take(first);
            _health.KnockedOut += Apply; _health.Restored += ReturnToSafety;
        }

        void Start() => Apply();

        void OnDestroy() { if (Instance == this) Instance = null; if (_vehicle && _health) _vehicle.Repositioned -= _health.ForgetMotion; }

        static readonly Vector3 DefaultSeat = new Vector3(0.36f, 0.2f, -0.2f);
        Vector3 Seat => _cabin ? _cabin.SeatPoint : DefaultSeat;
        float DoorSide => _cabin ? _cabin.DoorSide : 1.45f;

        // Makes a vehicle the player's: its body, its controls and the camera that follows it. The one before is left standing.
        void Take(VehicleController vehicle)
        {
            if (vehicle == _vehicle) return;
            if (_vehicle) { _vehicle.Repositioned -= _health.ForgetMotion; if (_vehicleInput) _vehicleInput.enabled = false; }
            // A vehicle that stood in a square of the world goes with him when he leaves it.
            if (vehicle && vehicle.gameObject.scene != gameObject.scene && Application.isPlaying) { if (World.WorldStreamer.Instance) World.WorldStreamer.Instance.Took(vehicle); vehicle.transform.SetParent(null, true); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(vehicle.gameObject, gameObject.scene); }
            _vehicle = vehicle; _vehicleBody = vehicle ? vehicle.GetComponent<Rigidbody>() : null; _vehicleInput = vehicle ? vehicle.GetComponent<VehicleInput>() : null; _cabin = vehicle ? vehicle.GetComponent<VehicleCabin>() : null;
            if (vehicle) { vehicle.Repositioned += _health.ForgetMotion; if (_followCamera) _followCamera.SetTarget(vehicle.transform); }
        }

        // The nearest vehicle with a door (either side) within reach of where the player stands.
        VehicleController FindNearby()
        {
            VehicleController best = null; float bestSqr = ReachMetres * ReachMetres;
            foreach (VehicleController v in VehicleController.All)
            {
                if (v.SpeedKmh > 12f) continue;                                    // nobody gets into it as it goes by
                if (VehicleRighting.Overturned(v))        // its doors are anywhere: beside any part of it will do
                {
                    float away = VehicleRighting.Box(v).SqrDistance(transform.position + Vector3.up * 0.8f); if (away < 1.8f * 1.8f && away < bestSqr) { bestSqr = away; best = v; }
                    continue;
                }
                var cabin = v.GetComponent<VehicleCabin>(); float side = cabin ? cabin.DoorSide : 1.45f, along = cabin ? cabin.SeatPoint.z : -0.2f;
                for (int s = -1; s <= 1; s += 2)
                {
                    float sqr = (v.transform.TransformPoint(new Vector3(s * side, 0f, along)) - transform.position).sqrMagnitude;
                    if (sqr < bestSqr) { bestSqr = sqr; best = v; }
                }
            }
            return Nearby = best;
        }

        void Update()
        {
            if (Current == Mode.Driving && _vehicle) transform.SetPositionAndRotation(_vehicle.transform.TransformPoint(Seat), Quaternion.Euler(0f, _vehicle.transform.eulerAngles.y, 0f));
            if (Current == Mode.OnFoot) FindNearby(); else Nearby = null;
            if (_suspended || GameState.MenuOpen || _health.IsDown || _righting || !_controls.EnterExit.WasPressedThisFrame()) return;
            if (Current == Mode.Driving) GetOut(); else if (!PushUpright()) GetIn();
        }

        /// <summary>Pushes the overturned vehicle within reach back onto its wheels. False if there is none.</summary>
        public bool PushUpright()
        {
            if (!CanRight) return false;
            StartCoroutine(PushOver(Nearby)); return true;
        }

        System.Collections.IEnumerator PushOver(VehicleController vehicle)
        {
            const float Seconds = 2.8f; _righting = true; _walker.Push(true); Vector3 from = VehicleRighting.PushFrom(vehicle), start = transform.position, stand = VehicleRighting.Stand(vehicle, from);
            for (float t = 0f; t < 0.35f; t += Time.deltaTime) { Stand(Vector3.Lerp(start, stand, t / 0.35f), -from); yield return null; }        // up to it, hands on
            yield return VehicleRighting.Right(vehicle, Seconds, Stand);
            _walker.Push(false); _righting = false;
        }

        void Stand(Vector3 at, Vector3 facing)
        {
            _body.enabled = false; transform.SetPositionAndRotation(at, Quaternion.LookRotation(facing)); _body.enabled = Current == Mode.OnFoot;
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime; _safeTimer -= dt;
            if (Current == Mode.Driving && _vehicleBody)
            {
                _health.FeelVehicle(_vehicleBody.linearVelocity, dt);
                if (_safeTimer <= 0f && !_health.IsDown && _vehicle.AllWheelsGrounded && _vehicle.transform.up.y > 0.9f) Remember(_vehicle.transform.position, _vehicle.transform.eulerAngles.y);
            }
            else if (Current == Mode.OnFoot && _safeTimer <= 0f && !_health.IsDown && _walker.Grounded && _walker.WaterDepth < 0.5f) Remember(transform.position, transform.eulerAngles.y);
        }

        void Remember(Vector3 position, float heading) { _safeTimer = 1f; _safePosition = position; _safeHeading = heading; _hasSafe = true; }

        /// <summary>Steps out beside the driver's door if the vehicle is nearly stopped and there is room; false if not.</summary>
        public bool GetOut()
        {
            if (!CanGetOut) return false;
            // The driver's side first, then across the cabin; out of one that has rolled over, wherever there is room round it.
            var ways = new System.Collections.Generic.List<Vector3>(); bool upright = _vehicle.transform.up.y > 0.7f;
            // Somebody standing at both doors does not lock him in: then round the ends.
            if (upright) { foreach (float side in new[] { DoorSide, -DoorSide }) ways.Add(_vehicle.transform.TransformPoint(new Vector3(side, 1.2f, Seat.z))); foreach (float along in new[] { -1.1f, 1.1f }) foreach (float side in new[] { DoorSide, -DoorSide }) ways.Add(_vehicle.transform.TransformPoint(new Vector3(side * 1.15f, 1.2f, Seat.z + along))); }
            else { Vector3 roof = VehicleRighting.PushFrom(_vehicle); for (int i = 0; i < 8; i++) ways.Add(_vehicle.transform.position + Quaternion.Euler(0f, i * 45f, 0f) * roof * 2.5f + Vector3.up * 1.6f); }
            foreach (Vector3 beside in ways)
            {
                // Onto the ground beside it, or into the water it is in: which, and whether at all, is a rule (Rules/Vehicles/Alighting).
                bool solid = Physics.Raycast(beside, Vector3.down, out RaycastHit ground, 4f, ~0, QueryTriggerInteraction.Ignore) && !ground.collider.attachedRigidbody;
                Rules.Vehicles.WayOut way = Rules.Vehicles.Alighting.At(solid, _vehicle.transform.position.y - ground.point.y, upright, WaterAround.Depth(beside));
                if (way == Rules.Vehicles.WayOut.None) continue;
                Vector3 feet = way == Rules.Vehicles.WayOut.Swimming ? WaterAround.Afloat(beside) : ground.point + Vector3.up * 0.05f;
                if (Physics.CheckCapsule(feet + Vector3.up * (_body.radius + 0.1f), feet + Vector3.up * (_body.height - _body.radius), _body.radius * 0.9f, ~0, QueryTriggerInteraction.Ignore)) continue;
                Current = Mode.OnFoot; _walker.Teleport(feet, _vehicle.transform.eulerAngles.y); Remember(feet, _vehicle.transform.eulerAngles.y); Apply(); return true;
            }
            return false;
        }

        /// <summary>
        /// Gets into the vehicle whose door is within reach. With <paramref name="fromAnywhere"/> and nothing within reach, gets back
        /// into the last vehicle driven wherever it is.
        /// </summary>
        public bool GetIn(bool fromAnywhere = false)
        {
            if (Current != Mode.OnFoot) return false;
            VehicleController target = FindNearby(); if (!target && fromAnywhere) target = _vehicle;
            if (!target || !Usable(target)) return false;
            TurnOut(target); Take(target); Current = Mode.Driving; Nearby = null; _health.ForgetMotion(); Apply(); return true;
        }

        /// <summary>Puts the player at the controls of a particular vehicle from wherever they are (a mission, a recovery, a test).</summary>
        public bool GetInto(VehicleController vehicle)
        {
            if (!vehicle) return false;
            TurnOut(vehicle); Take(vehicle); Current = Mode.Driving; Nearby = null; _health.ForgetMotion(); Apply(); return true;
        }

        // Whoever was driving gets out on the far side and is left standing there.
        static void TurnOut(VehicleController vehicle)
        {
            var other = vehicle.GetComponent<TrafficDriver>(); if (other && other.enabled) other.GiveUp();
        }

        /// <summary>Puts the player on foot somewhere, wherever he was: at the start of the game, or after a cutscene.</summary>
        public void StandAt(Vector3 feet, float heading) { Current = Mode.OnFoot; Nearby = null; _walker.Teleport(feet, heading); Remember(feet, heading); Apply(); }

        /// <summary>Takes the cameras and controls away from the player (god mode) or gives them back.</summary>
        public void Suspend(bool suspended) { _suspended = suspended; Apply(); }

        // One place decides who is switched on, so the pieces can never disagree.
        void Apply()
        {
            bool live = !_suspended, down = _health.IsDown, driving = Current == Mode.Driving;
            _controls.Mode = driving ? ControlContext.Driving : ControlContext.OnFoot;
            if (_vehicleInput) _vehicleInput.enabled = live && driving && !down;
            _body.enabled = !driving; _walker.enabled = live && !driving && !down;
            if (_followCamera) _followCamera.enabled = live && driving;
            if (_footCamera) _footCamera.enabled = live && !driving;
        }

        void ReturnToSafety()
        {
            // His vehicle has gone up in flames round him: he wakes at home.
            if (Current == Mode.Driving && _vehicle && !Usable(_vehicle) && TryGetComponent(out HomeLife life) && HomeLife.Home()) { life.ComeOutOf(HomeLife.Home()); life.BringVehicleHome(); Apply(); return; }
            if (_hasSafe)
            {
                if (Current == Mode.Driving && _vehicle) _vehicle.Teleport(_safePosition + Vector3.up * 0.4f, Quaternion.Euler(0f, _safeHeading, 0f));
                else _walker.Teleport(_safePosition + Vector3.up * 0.05f, _safeHeading);
            }
            Apply();
        }
    }
}
