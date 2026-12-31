using System.Collections.Generic;
using System.Linq;
using Idukki.Core;
using Idukki.DevTools;
using Idukki.Player;
using Idukki.Rendering;
using Idukki.Rules.World;
using Idukki.Vehicles;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Idukki.World
{
    /// <summary>
    /// Keeps the squares of the world round the player loaded and the rest on disk, so that a world of any size costs a computer no more than its
    /// nearest few square kilometres. Which are to be there is the rule's (Rules/World/Squares). Where a square is not loaded, a plain stand-in of its
    /// hills is shown. If the player gets somewhere before its square is there (he was put there), the world stands still for the moment it takes.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public sealed class WorldStreamer : MonoBehaviour
    {
        [SerializeField] Vector2 _corner;
        [SerializeField] float _size = 2048f;
        [SerializeField] int _across, _along;
        [SerializeField] bool[] _exists = new bool[0];
        [SerializeField] GameObject[] _farAway = new GameObject[0];

        readonly HashSet<VehicleController> _waiting = new HashSet<VehicleController>();

        // A vehicle he has driven is moved out of its square and stays in the world for good (PlayerSession.Take). The square's file still holds it, so
        // each time the square came back it brought the same vehicle again: a second auto standing inside the first. Every vehicle of a square is
        // therefore known by its place in the square's file, and one that was taken is left out when the square is loaded again.
        readonly Dictionary<VehicleController, string> _from = new Dictionary<VehicleController, string>();
        readonly HashSet<string> _taken = new HashSet<string>();

        Squares _squares;
        AsyncOperation _busy;
        int _coming = -1;
        bool _holding;

        public static WorldStreamer Instance { get; private set; }

        /// <summary>True when the ground under the player is there.</summary>
        public bool Ready { get; private set; }

        /// <summary>The square he is in is there, and none is on its way in or out.</summary>
        public bool Settled => Ready && _busy == null;

        public Vector2 Corner => _corner;

        public float Size => _size;

        public Vector2 Extent => new Vector2(_across * _size, _along * _size);

        /// <summary>Further squares to load than graphics alone would; tests set 0 to have only what is under the player.</summary>
        public float? ReachOverride { get; set; }

        Squares Map => _squares ??= new Squares(_corner.x, _corner.y, _size, _across, _along, _exists);

        float Reach => ReachOverride ?? Squares.ReachOf(QualityLevels.Instance ? (int)QualityLevels.Instance.Current : 1);

        public static string SceneOf(int x, int z) => $"Tile_{x}_{z}";

        public void Configure(Vector2 corner, float size, int across, int along, bool[] exists, GameObject[] farAway)
        {
            _corner = corner;
            _size = size;
            _across = across;
            _along = along;
            _exists = exists;
            _farAway = farAway;
            _squares = null;
        }

        /// <summary>Whether the place lies in a square that was built.</summary>
        public bool Exists(Vector3 at) => Map.Exists(at.x, at.z);

        /// <summary>Whether the square a place is in is loaded (or there is none there to load).</summary>
        public bool IsLoaded(Vector3 at) => Map.IsHere(at.x, at.z);

        /// <summary>Tell the world that this vehicle now goes where the player goes: its square will not bring it again.</summary>
        public void Took(VehicleController vehicle)
        {
            if (!vehicle || !_from.Remove(vehicle, out string key)) return;
            _taken.Add(key);
        }

        public void ShowStandIn(int x, int z, bool shown) => Stand(Map.Number(x, z), shown);

        static Vector3 Where()
        {
            Camera eye = Camera.main;
            if (eye && eye.TryGetComponent(out GodMode god) && god.Active) return eye.transform.position;
            if (PlayerSession.Instance) return PlayerSession.Instance.transform.position;
            return eye ? eye.transform.position : Vector3.zero;
        }

        void Awake()
        {
            Instance = this;
            for (int s = 0; s < SceneManager.sceneCount; s++) Note(SceneManager.GetSceneAt(s).name);        // the editor may have squares open already
            Hold(true);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_holding) Time.timeScale = 1f;
        }

        void Update()
        {
            Vector3 at = Where();
            Ready = IsLoaded(at);
            foreach (VehicleController v in VehicleController.All) Keep(v);
            Hold(!Ready);
            if (_busy != null && !Done()) return;
            float reach = Reach;
            int next = Map.NextToCome(at.x, at.z, reach);
            if (next >= 0) Load(next);
            else Unload(Map.NextToGo(at.x, at.z, reach));
        }

        // One thing at a time: whether what was begun is finished, and then what comes of it.
        bool Done()
        {
            if (!_busy.isDone) return false;
            _busy = null;
            if (_coming < 0)
            {
                Resources.UnloadUnusedAssets();
                return true;
            }

            Arrived(_coming);
            Terrain.SetConnectivityDirty();
            return true;
        }

        void Load(int number)
        {
            string scene = NameOf(number);
            _coming = number;
            _busy = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Additive);
            if (_busy != null) return;
            Map.IsMissing(number);
            Debug.LogError("Missing square " + scene);
        }

        void Unload(int number)
        {
            if (number < 0) return;
            _coming = -1;
            Stand(number, true);
            Map.Went(number);
            _busy = SceneManager.UnloadSceneAsync(NameOf(number));
        }

        string NameOf(int number)
        {
            (int x, int z) = Map.PlaceOf(number);
            return SceneOf(x, z);
        }

        void Note(string scene)
        {
            for (int number = 0; number < _exists.Length; number++)
            {
                if (NameOf(number) == scene) Arrived(number);
            }
        }

        void Arrived(int number)
        {
            Map.Came(number);
            Stand(number, false);
            Scene square = SceneManager.GetSceneByName(NameOf(number));
            if (!square.IsValid() || !square.isLoaded) return;
            foreach (VehicleController gone in _from.Keys.Where(v => !v).ToArray()) _from.Remove(gone);
            int n = 0;
            foreach (VehicleController v in square.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<VehicleController>(true)))
            {
                string key = square.name + "/" + n++;
                _from[v] = key;
                if (!_taken.Contains(key)) continue;
                _from.Remove(v);
                v.gameObject.SetActive(false);
                Destroy(v.gameObject);
            }
        }

        void Stand(int number, bool shown)
        {
            if (number >= 0 && number < _farAway.Length && _farAway[number]) _farAway[number].SetActive(shown);
        }

        // The world waits; a menu that is open keeps it waiting for its own reasons.
        void Hold(bool on)
        {
            bool was = _holding;
            _holding = on;
            if (GameState.MenuOpen) return;
            if (on) Time.timeScale = 0f;
            else if (was) Time.timeScale = 1f;
        }

        // A vehicle left where the ground is no longer loaded waits there instead of falling through the world.
        void Keep(VehicleController v)
        {
            if (!v || IsLoaded(v.transform.position) != _waiting.Contains(v)) return;
            var body = v.GetComponent<Rigidbody>();
            if (_waiting.Remove(v))
            {
                body.isKinematic = false;
                return;
            }

            if (body.isKinematic) return;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
            _waiting.Add(v);
        }
    }
}
