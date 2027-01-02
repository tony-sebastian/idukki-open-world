using System.Collections.Generic;
using Idukki.Rules.Water;
using OpenWorld.Core;
using OpenWorld.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Idukki.Animals
{
    /// <summary>
    /// A mugger in the world: what it sees, where it goes, and the bank and the water under it. What it is about is the rule's
    /// (Rules/Water/CrocodileMind), and so are how it gets about (CrocodileGait) and which places suit it (CrocodilePlaces); how its body moves is
    /// <see cref="CrocodileBody"/>'s. It goes for the player only.
    /// </summary>
    public sealed partial class Crocodile : MonoBehaviour
    {
        [AutoStaticsCleanup]
        public static readonly List<Crocodile> All = new List<Crocodile>();

        CrocodileMind _mind;
        CrocodileBody _body;
        CrocodileGait _gait;
        CrocodilePrey _prey;
        CrocodileWay _way;

        public CrocodileMood Now => _mind.Now;

        public float Speed => _gait.Speed;

        public int Bites { get; private set; }

        public void Settle(Vector3 home, float heading, CrocodileMood mood)
        {
            _way = new CrocodileWay(transform, home);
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
            if (dt <= 0f || _mind == null)
            {
                return;
            }

            Vector3 at = transform.position;
            bool swims = CrocodileSurroundings.Deep(at, out Water water) > CrocodilePlaces.SwimsIn;
            Vector3 him = _prey.Look();
            _mind.Step(_prey.Seen(water, swims, _way.Goal), Mathf.PerlinNoise(Time.time * 0.05f, _way.Home.x), dt);
            if (_mind.FacesHim)
            {
                Face(him, 70f, dt);
            }

            if (_mind.Splashes)
            {
                Splash(new Vector3(at.x, water.Surface, at.z) + transform.forward * 1.4f);
            }

            if (_mind.Bite > 0f)
            {
                Bite(him);
            }

            _way.Choose(_mind, him);
            Move(at, swims, dt);
        }

        void LateUpdate()
        {
            if (_mind == null)
            {
                return;
            }

            _body.Pose(Speed, _gait.Dry, _gait.Bend, _mind.Holds ? 3f : _mind.Jaw, Mathf.Min(Time.deltaTime, 0.05f));
        }

        void Bite(Vector3 him)
        {
            Bites++;
            _body.Snap();
            _prey.Bitten(_mind.Bite);
            EffectSounds.Play("Splash_Small", him, 0.7f, 8f);
            if (WaterMap.Find(him, out Water w))
            {
                WaterEffects.Splash(new Vector3(him.x, w.Surface, him.z), 0.55f);
            }
        }

        static void Splash(Vector3 at)
        {
            WaterEffects.Splash(at, 0.5f);
            EffectSounds.Play("Splash_Big", at, 0.8f, 10f);
        }

        void Move(Vector3 at, bool swims, float dt)
        {
            if (Now != CrocodileMood.Basking)
            {
                Face(_way.Goal, _mind.Turns, dt);
            }

            _gait.Quicken(_mind.Speed, _mind.Quickens, dt);
            Vector3 step = at + transform.forward * (Speed * dt);
            bool wet = CrocodileSurroundings.Deep(step, out Water water) > CrocodilePlaces.FloatsFrom(Now);
            if (CrocodilePlaces.RunsAground(Now, wet))
            {
                step = BackTowardsHome(at, swims, dt);
                wet = CrocodileSurroundings.Deep(step, out water) > CrocodilePlaces.WadesIn;
            }

            float bed = Ground.Height(new Vector3(step.x, at.y, step.z), at.y);
            if (wet)
            {
                step += water.Flow * (0.4f * dt);
            }

            step.y = _gait.Rise(at.y, bed, wet ? water.Surface : null, _mind.Depth, _mind.Dives, dt);
            Quaternion lies = Quaternion.FromToRotation(Vector3.up, Up(step, bed)) * Quaternion.Euler(0f, _gait.Heading, 0f);
            transform.SetPositionAndRotation(step, Quaternion.Slerp(transform.rotation, lies, 1f - Mathf.Exp(-6f * dt)));
            if (wet && _gait.Depth < 0.5f && Speed > 0.5f)
            {
                Wake(new Vector3(step.x, water.Surface, step.z), dt);
            }
        }

        Vector3 BackTowardsHome(Vector3 at, bool swims, float dt)
        {
            _gait.Stop();
            _way.Turns();
            Face(_way.Home, 60f, dt);
            return swims ? at : Vector3.MoveTowards(at, _way.Home, 0.6f * dt);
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
            if (way.sqrMagnitude >= 0.04f)
            {
                wanted = Quaternion.LookRotation(way).eulerAngles.y;
            }

            _gait.Turn(wanted, turn, dt);
        }
    }
}
