using System.Collections.Generic;
using Idukki.Audio;
using Idukki.Rules.Water;
using Idukki.World;
using UnityEngine;

namespace Idukki.Animals
{
    /// <summary>
    /// A mugger in the world: what it sees, where it goes, and the bank and the water under it. What it is about is the rule's
    /// (Rules/Water/CrocodileMind), and so are how it gets about (CrocodileGait) and which places suit it (CrocodilePlaces); how its body moves is
    /// <see cref="CrocodileBody"/>'s. It goes for the player only.
    /// </summary>
    public sealed class Crocodile : MonoBehaviour
    {
        public static readonly List<Crocodile> All = new List<Crocodile>();

        CrocodileMind _mind;
        CrocodileBody _body;
        CrocodileGait _gait;
        CrocodilePrey _prey;
        Vector3 _home;
        Vector3 _goal;

        public CrocodileMood Now => _mind.Now;

        public float Speed => _gait.Speed;

        public int Bites { get; private set; }

        public void Settle(Vector3 home, float heading, CrocodileMood mood)
        {
            _home = _goal = home;
            _mind = new CrocodileMind(mood, new System.Random(Random.Range(0, int.MaxValue)));
            _gait = new CrocodileGait(heading, mood == CrocodileMood.Basking ? 0f : CrocodileMind.EyesOut);
            transform.SetPositionAndRotation(home, Quaternion.Euler(0f, heading, 0f));
        }

        void Awake()
        {
            _body = new CrocodileBody(transform);
            _prey = new CrocodilePrey(transform);
        }

        void OnEnable() => All.Add(this);

        void OnDisable() => All.Remove(this);

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f || _mind == null) return;
            Vector3 at = transform.position;
            bool swims = CrocodileSurroundings.Deep(at, out Water water) > CrocodilePlaces.SwimsIn;
            Vector3 him = _prey.Look();
            _mind.Step(_prey.Seen(water, swims, _goal), Mathf.PerlinNoise(Time.time * 0.05f, _home.x), dt);
            if (_mind.FacesHim) Face(him, 70f, dt);
            if (_mind.Splashes) Splash(new Vector3(at.x, water.Surface, at.z) + transform.forward * 1.4f);
            if (_mind.Bite > 0f) Bite(him);
            Choose(him);
            Move(at, swims, dt);
        }

        void LateUpdate()
        {
            if (_mind == null) return;
            _body.Pose(Speed, _gait.Dry, _gait.Bend, _mind.Holds ? 3f : _mind.Jaw, Mathf.Min(Time.deltaTime, 0.05f));
        }

        void Bite(Vector3 him)
        {
            Bites++;
            _body.Snap();
            _prey.Bitten(_mind.Bite);
            EffectSounds.Play("Splash_Small", him, 0.7f, 8f);
            if (WaterMap.Find(him, out Water w)) WaterEffects.Splash(new Vector3(him.x, w.Surface, him.z), 0.55f);
        }

        static void Splash(Vector3 at)
        {
            WaterEffects.Splash(at, 0.5f);
            EffectSounds.Play("Splash_Big", at, 0.8f, 10f);
        }

        void Choose(Vector3 him)
        {
            switch (_mind.Goal)
            {
                case CrocodileGoal.Him:
                    _goal = him;
                    break;
                case CrocodileGoal.Anywhere:
                    _goal = CrocodileSurroundings.Somewhere(_home, _mind.Wanders);
                    break;
                case CrocodileGoal.AwayFromHim:
                    _goal = CrocodileSurroundings.AwayFrom(him, transform, _home);
                    break;
                case CrocodileGoal.ABank:
                    bool lies = CrocodileSurroundings.Bank(transform.position, out Vector3 bank);
                    if (lies) _goal = bank;
                    _mind.FoundABank(lies);
                    break;
                case CrocodileGoal.DeepWater:
                    bool deep = CrocodileSurroundings.NearestWater(transform.position, out Vector3 there);
                    if (deep) _home = there;
                    _goal = _home;
                    _mind.FoundWater(deep);
                    break;
            }
        }

        void Move(Vector3 at, bool swims, float dt)
        {
            if (Now != CrocodileMood.Basking) Face(_goal, _mind.Turns, dt);
            _gait.Quicken(_mind.Speed, _mind.Quickens, dt);
            Vector3 step = at + transform.forward * (Speed * dt);
            bool wet = CrocodileSurroundings.Deep(step, out Water water) > CrocodilePlaces.FloatsFrom(Now);
            if (CrocodilePlaces.RunsAground(Now, wet))
            {
                step = BackTowardsHome(at, swims, dt);
                wet = CrocodileSurroundings.Deep(step, out water) > CrocodilePlaces.WadesIn;
            }

            float bed = Ground.Height(new Vector3(step.x, at.y, step.z), at.y);
            if (wet) step += water.Flow * (0.4f * dt);
            step.y = _gait.Rise(at.y, bed, wet ? water.Surface : null, _mind.Depth, _mind.Dives, dt);
            Quaternion lies = Quaternion.FromToRotation(Vector3.up, Up(step, bed)) * Quaternion.Euler(0f, _gait.Heading, 0f);
            transform.SetPositionAndRotation(step, Quaternion.Slerp(transform.rotation, lies, 1f - Mathf.Exp(-6f * dt)));
            if (wet && _gait.Depth < 0.5f && Speed > 0.5f) Wake(new Vector3(step.x, water.Surface, step.z), dt);
        }

        Vector3 BackTowardsHome(Vector3 at, bool swims, float dt)
        {
            _gait.Stop();
            _goal = _home;
            Face(_home, 60f, dt);
            return swims ? at : Vector3.MoveTowards(at, _home, 0.6f * dt);
        }

        Vector3 Up(Vector3 at, float bed)
        {
            return _gait.Dry <= 0.02f ? Vector3.up : Vector3.Slerp(Vector3.up, CrocodileSurroundings.Up(at, transform, bed), _gait.Dry);
        }

        void Wake(Vector3 at, float dt)
        {
            WaterEffects.Wake(at, transform.forward * Speed, transform.right * 0.25f, dt);
        }

        void Face(Vector3 to, float turn, float dt)
        {
            Vector3 way = to - transform.position;
            way.y = 0f;
            float? wanted = null;
            if (way.sqrMagnitude >= 0.04f) wanted = Quaternion.LookRotation(way).eulerAngles.y;
            _gait.Turn(wanted, turn, dt);
        }
    }
}
