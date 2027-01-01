using System;
using System.Collections.Generic;
using System.Linq;
using Idukki.Player;
using Idukki.Rules.Nature;
using Idukki.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Idukki.Nature
{
    /// <summary>
    /// The birds you see. Kites and eagles circle high over the listener on still wings; crows, mynas, egrets and parakeets cross the sky in small parties
    /// at tree-top height (<see cref="BirdParties"/>), and some stand about on the ground (<see cref="BirdFlocks"/>). Nothing here is scripted to a place:
    /// parties appear at the edge of sight, fly over and are gone, so there are always a few birds about and never the same ones.
    /// </summary>
    public sealed partial class BirdLife : MonoBehaviour
    {
        [SerializeField]
        List<Kind> _kinds = new List<Kind>();

        [SerializeField]
        int _most = 24; // birds in the air at once

        [SerializeField]
        float _sight = 230f; // parties appear and vanish this far from the camera

        [SerializeField]
        float _quietMin = 4f;

        [SerializeField]
        float _quietMax = 16f; // seconds between one party setting off and the next

        readonly System.Random _dice = new System.Random(0x1234567);
        BirdParties _sky;
        BirdFlocks _ground;
        float _wait = 1f;

        [AutoStaticsCleanup]
        public static BirdLife Instance { get; private set; }

        public IReadOnlyList<Kind> Kinds => _kinds;

        /// <summary>Birds in the air now.</summary>
        public int InTheAir => _sky.Count;

        /// <summary>Birds standing about on the ground now, and how often some have been put to flight.</summary>
        public int OnTheGround => _ground.Count;

        public int TakenOff => _ground.TakenOff;

        public void Configure(List<Kind> kinds) => _kinds = kinds;

        /// <summary>Height of the ground under a point (the highest terrain there), or the point's own height where there is none.</summary>
        public static float Ground(Vector3 at) => World.Ground.Height(at, at.y);

        /// <summary>Every bird in the air: its kind, its body and its two wings.</summary>
        public IEnumerable<(string kind, Transform body, Transform leftWing, Transform rightWing)> Birds()
        {
            return _sky.All.Select(b => (b.kind.Name, b.bird.Root, b.bird.Left, b.bird.Right));
        }

        /// <summary>How much of its climb the bird's party has behind it: 0 as it leaves the ground, 1 at its height.</summary>
        public float Climbed(Transform body) => _sky.All.Where(b => b.bird.Root == body).Select(b => b.rise).DefaultIfEmpty(1f).First();

        void Awake()
        {
            Instance = this;
            _sky = new BirdParties(transform, _dice);
            _ground = new BirdFlocks(transform, _sky, _dice);
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // The sky is not empty when the game begins: the soaring birds are already up.
        void Start()
        {
            Camera eye = Camera.main;
            if (!eye)
            {
                return;
            }

            foreach (Kind kind in _kinds.Where(k => k.Soars && k.Prefab))
            {
                _sky.Launch(kind, eye.transform.position, _sight);
            }
        }

        void Update()
        {
            Camera eye = Camera.main;
            if (!eye || _kinds.Count == 0)
            {
                return;
            }

            Vector3 here = eye.transform.position;
            float dt = Time.deltaTime;
            float now = Time.time;
            bool pours = Weather.Instance && Weather.Instance.Raining >= 0.4f;
            bool night = Daylight.Instance && Daylight.Elevation(Daylight.Instance.Hour) < -1f;
            bool fair = !pours && !night;
            PlayerSession him = PlayerSession.Instance;
            bool afoot = him && him.Current == PlayerSession.Mode.OnFoot;
            _ground.Step(_kinds, here, afoot ? him.transform.position : here, fair, now, dt);
            _sky.Step(here, _sight, now, dt);
            _wait -= dt;
            if (_wait > 0f || !fair)
            {
                return;
            }

            _wait = Mathf.Lerp(_quietMin, _quietMax, (float)_dice.NextDouble());
            Launch(here);
        }

        void Launch(Vector3 here)
        {
            bool water = Water(here);
            int which = Flight.Pick(_kinds.Select(k => k.CrossesHere(water) ? k.Commonness : 0f).ToList(), (float)_dice.NextDouble());
            if (which >= 0 && InTheAir + _kinds[which].PartyMax <= _most)
            {
                _sky.Launch(_kinds[which], here, _sight);
            }
        }

        // Is there any water round about?
        static bool Water(Vector3 at)
        {
            for (int k = 0; k < 12; k++)
            {
                Vector3 there = at + Quaternion.Euler(0f, k * 30f, 0f) * Vector3.forward * (k % 2 == 0 ? 25f : 55f);
                if (WaterMap.Find(there, out float _))
                {
                    return true;
                }
            }

            return false;
        }

        [Serializable]
        public sealed class Kind
        {
            public string Name;
            public GameObject Prefab;
            public bool Soars; // circles on still wings instead of flying across
            public float Speed = 9f; // metres per second
            public float BeatsPerSecond = 4f;
            public float BeatDegrees = 38f;
            public float Glides; // share of the time spent gliding between bursts of wing-beats, 0..1
            public int PartyMin = 1;
            public int PartyMax = 3;
            public float HeightMin = 15f;
            public float HeightMax = 35f; // metres above the ground
            public float Commonness = 1f;
            public float Legs;
            public float Lands; // length of leg, and how often it is met on the ground; 0: never
            public bool LandsByWater;
            public bool NeedsWater; // settles in wet grass by preference; is only seen along water

            /// <summary>Whether it may be seen crossing the sky here.</summary>
            public bool CrossesHere(bool water) => !Soars && Prefab && (water || !NeedsWater);
        }
    }
}
