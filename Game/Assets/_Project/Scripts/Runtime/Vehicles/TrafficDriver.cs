using System.Collections.Generic;
using Idukki.World;
using UnityEngine;

namespace Idukki.Vehicles
{
    /// <summary>
    /// Drives a vehicle along the roads as people here do: keeps left, slows for bends, does not run into what is ahead, sounds the horn at whoever
    /// stands in the way. It works the same pedals and wheel as the player, so the vehicle weighs, climbs, slides and crashes like his.
    /// </summary>
    [RequireComponent(typeof(VehicleController), typeof(VehicleInput))]
    public sealed class TrafficDriver : MonoBehaviour
    {
        const int Ahead = 26;                               // points of road kept in view: about 50 m
        const float SidewaysG = 0.17f, Braking = 2.6f, Gap = 2.6f, SeesEvery = 0.12f;

        [SerializeField] GameObject _driver, _onFoot;       // the body in the seat, and the same person standing
        [SerializeField] float _cruiseKmh = 34f, _halfLength = 1.8f, _halfWidth = 0.8f;

        VehicleController _vehicle; VehicleInput _input; Rigidbody _body; readonly List<int> _way = new List<int>(); readonly List<int> _scratch = new List<int>(); readonly RaycastHit[] _seen = new RaycastHit[12];
        System.Random _chance = new System.Random(1); float _look, _clear = 99f, _blockedFor, _stuckFor; bool _bySomebody; Vector3 _toEnd; int _from; float _passing, _over, _backing;

        public bool Driving => _driver && _driver.activeSelf;
        /// <summary>Seconds it has been trying to go and not moving.</summary>
        public float StuckFor => _stuckFor;
        /// <summary>How far to the left of the middle of the road it is, in metres, and how far off its line. For tests.</summary>
        public float OffLine { get; private set; }
        public bool Lost => _way.Count < 4;

        public void Configure(GameObject driver, GameObject onFoot, float cruiseKmh, float halfLength, float halfWidth) { _driver = driver; _onFoot = onFoot; _cruiseKmh = cruiseKmh; _halfLength = halfLength; _halfWidth = halfWidth; }

        void Awake() { _vehicle = GetComponent<VehicleController>(); _input = GetComponent<VehicleInput>(); _body = GetComponent<Rigidbody>(); }

        /// <summary>Sets off from a point of the road towards the next one.</summary>
        public void SetOff(int at, int towards, int seed)
        {
            _chance = new System.Random(seed); _way.Clear(); _way.Add(at); _way.Add(towards); RoadGraph road = RoadGraph.Instance; _toEnd = road.Point(towards) - road.Point(at); _from = at; LookAhead(); _blockedFor = _stuckFor = _passing = _over = _backing = 0f; _clear = 99f;
            Vector3 along = road.Point(towards) - road.Point(at); Quaternion heading = Quaternion.LookRotation(along);
            _vehicle.Teleport(Lane(0) + heading * Vector3.up * (_vehicle.GetComponent<VehicleCabin>().Floor < 0f ? 0.45f : 0.62f), heading); _driver.SetActive(true); _input.Autopilot = true; _input.enabled = true;
            _body.linearVelocity = heading * Vector3.forward * (_cruiseKmh / 3.6f * 0.6f);
        }

        /// <summary>He gets out on the side away from the player and leaves it to him.</summary>
        public void GiveUp()
        {
            if (_onFoot)
            {
                float side = Player.PlayerSession.Instance && transform.InverseTransformPoint(Player.PlayerSession.Instance.transform.position).x > 0f ? -1f : 1f;
                Instantiate(_onFoot, transform.TransformPoint(new Vector3(side * (_halfWidth + 0.9f), 0f, 0f)), Quaternion.Euler(0f, transform.eulerAngles.y + side * -90f, 0f));
            }
            _driver.SetActive(false); _input.Autopilot = false; _input.enabled = false; enabled = false;
        }

        void LookAhead()
        {
            RoadGraph road = RoadGraph.Instance;
            for (int hops = 0; _way.Count < Ahead && hops < 60; hops++)
            {
                // The way he is going over the last few metres, not the last step: junction points of two roads lie on or near one another.
                Vector3 end = road.Point(_way[^1]), way = _toEnd; for (int k = _way.Count - 2; k >= 0; k--) { Vector3 d = end - road.Point(_way[k]); d.y = 0f; if (d.sqrMagnitude > 2.5f) { way = d; break; } }
                _toEnd = way; int on = road.GoOn(way, _from, _way[^1], _chance, _scratch); if (on < 0 || _way.Contains(on)) break;
                Vector3 step = road.Point(on) - end; step.y = 0f; _from = _way[^1]; if (step.sqrMagnitude < 0.6f) _way[^1] = on; else _way.Add(on);
            }
        }

        // The middle of the left lane at a point of the way ahead. On a narrow road the wheels stay on the tarmac.
        Vector3 Lane(int i)
        {
            RoadGraph road = RoadGraph.Instance; int a = Mathf.Max(0, i - 2), b = Mathf.Min(_way.Count - 1, i + 2); Vector3 along = road.Point(_way[b]) - road.Point(_way[a]); along.y = 0f; along.Normalize();
            float half = road.HalfWidth(_way[i]); return road.Point(_way[i]) + new Vector3(-along.z, 0f, along.x) * (Mathf.Min(half * 0.5f, half - _halfWidth - 0.25f) * (1f - 2f * _over));
        }

        void FixedUpdate()
        {
            if (!_input.Autopilot || _way.Count < 2) return;
            float dt = Time.fixedDeltaTime, speed = Vector3.Dot(_body.linearVelocity, transform.forward); Vector3 me = transform.position, nose = transform.forward; nose.y = 0f; nose.Normalize();
            while (_way.Count > 2) { Vector3 on = Lane(1) - me; on.y = 0f; Vector3 along = Lane(1) - Lane(0); along.y = 0f; if (on.sqrMagnitude > 0.3f && Vector3.Dot(on, along) > 0f && on.sqrMagnitude < 900f) break; _way.RemoveAt(0); }
            LookAhead();

            // Steer for a spot on the lane, further off the faster he goes.
            float reach = Mathf.Clamp(3.5f + speed * 0.75f, 4f, 13f), gone = 0f; Vector3 last = me, aim = Lane(_way.Count - 1); int i = 1;
            for (; i < _way.Count; i++) { Vector3 p = Lane(i); gone += Vector3.Distance(last, p); last = p; if (gone >= reach) { aim = p; break; } }
            Vector3 to = aim - me; to.y = 0f; float angle = Vector3.SignedAngle(nose, to, Vector3.up), lockNow = Mathf.Max(6f, _vehicle.LockNow);
            float wheel = Mathf.Atan(2f * _vehicle.Wheelbase * Mathf.Sin(angle * Mathf.Deg2Rad) / Mathf.Max(2f, to.magnitude)) * Mathf.Rad2Deg; float steer = Mathf.Clamp(wheel / lockNow, -1f, 1f);
            Vector3 line = Lane(1) - Lane(0), off = me - Lane(0); line.y = 0f; off.y = 0f; line.Normalize(); OffLine = Mathf.Abs(line.x * off.z - line.z * off.x);

            // How fast: the sharpest bend within braking distance, the end of the road, and whatever stands in the way.
            float wanted = _cruiseKmh / 3.6f * Mathf.Lerp(1f, VehicleSpec.ClimbSpeed, _vehicle.ClimbHelp), on2 = 0f; RoadGraph road = RoadGraph.Instance;
            for (int k = 1; k + 4 < _way.Count; k++)
            {
                Vector3 a = road.Point(_way[Mathf.Max(0, k - 3)]), b = road.Point(_way[k]), c = road.Point(_way[k + 3]); on2 += Vector3.Distance(road.Point(_way[k - 1]), b); Vector3 ab = b - a, bc = c - b; ab.y = bc.y = 0f; float turn = Vector3.Angle(ab, bc) * Mathf.Deg2Rad; if (turn < 0.03f) continue;
                float radius = (ab.magnitude + bc.magnitude) * 0.5f / turn, bend = Mathf.Sqrt(SidewaysG * 9.81f * Mathf.Max(3f, radius)); wanted = Mathf.Min(wanted, Mathf.Sqrt(bend * bend + 2f * Braking * 0.6f * on2));
            }
            if (_way.Count < Ahead) wanted = Mathf.Min(wanted, Mathf.Sqrt(2f * Braking * Mathf.Max(0f, Vector3.Distance(me, road.Point(_way[^1])) - 4f)));
            if ((_look -= dt) <= 0f) { _look = SeesEvery; See(aim, speed); }
            wanted = Mathf.Min(wanted, Mathf.Sqrt(2f * Braking * Mathf.Max(0f, _clear - Gap)));

            // Something standing in the lane is driven round, on the other side if that is free; wedged against something, he backs off and tries again.
            if (_blockedFor > 3f && _passing <= 0f) _passing = 7f; _passing -= dt; _over = Mathf.MoveTowards(_over, _passing > 0f ? 1f : 0f, dt * 0.8f);
            if (_stuckFor > 4f && (_blockedFor <= 0f || _stuckFor > 9f) && _backing <= 0f) { _backing = 1.8f; _stuckFor = 0.6f; }
            if (_backing > 0f) { _backing -= dt; _input.Drive(-0.6f, -steer, false, false); return; }

            float gas = Mathf.Clamp((wanted - speed) * 0.45f, -1f, 1f); bool stop = wanted < 0.4f && speed < 1.4f; if (speed < 1.4f && gas < 0f) gas = 0f;
            _blockedFor = _clear < Gap + 2.5f && speed < 1f ? _blockedFor + dt : 0f; _stuckFor = speed < 0.5f ? _stuckFor + dt : 0f;
            bool horn = _bySomebody && _blockedFor > 1.6f && _blockedFor % 5f < 2.0f && _blockedFor % 5f > 1.6f;
            _input.Drive(stop ? 0f : gas, steer, stop, horn);
        }

        // The nearest thing in the way within stopping distance. The road itself and what grows beside it do not count.
        void See(Vector3 aim, float speed)
        {
            Vector3 from = transform.TransformPoint(new Vector3(0f, 0.35f, _halfLength * 0.5f)), way = aim - transform.position; way.y = transform.forward.y * way.magnitude; float far = _halfLength * 0.5f + Gap + 2f + speed * speed / (2f * Braking) + speed * 0.4f;
            _clear = 99f; _bySomebody = false; int n = Physics.SphereCastNonAlloc(from, _halfWidth * 0.8f, way.normalized, _seen, far, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                RaycastHit hit = _seen[i]; if (hit.collider.attachedRigidbody == _body || hit.distance <= 0f || hit.normal.y > 0.5f) continue;
                bool moves = hit.collider.attachedRigidbody || hit.collider is CharacterController; if (!moves) continue;       // walls and trees are beside the road, and his line keeps him off them
                float gap = hit.distance - _halfLength * 0.5f; Rigidbody other = hit.collider.attachedRigidbody; if (other && !other.isKinematic) gap += Mathf.Max(0f, Vector3.Dot(other.linearVelocity, transform.forward)) * 0.8f;
                if (gap < _clear) { _clear = gap; _bySomebody = true; }
            }
        }
    }
}
