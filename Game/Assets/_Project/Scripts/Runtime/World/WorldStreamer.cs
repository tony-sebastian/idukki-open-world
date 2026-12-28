using System.Collections.Generic;
using Idukki.Core;
using Idukki.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Idukki.World
{
    /// <summary>
    /// Keeps the squares of the world round the player loaded and the rest on disk, so that a world of any size costs a computer no more than its
    /// nearest few square kilometres. Where a square is not loaded, a plain stand-in of its hills is shown. If the player gets somewhere before
    /// its square is there (he was put there), the world stands still for the moment it takes.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public sealed class WorldStreamer : MonoBehaviour
    {
        const float Keep = 260f;                            // a square goes only when it is this much further away than where it came
        static readonly float[] Reach = { 380f, 520f, 700f, 900f, 1100f };        // metres to a square's edge, from Extra Low to Ultra

        [SerializeField] Vector2 _corner; [SerializeField] float _size = 2048f; [SerializeField] int _across, _along; [SerializeField] bool[] _exists = new bool[0]; [SerializeField] GameObject[] _farAway = new GameObject[0];

        public static WorldStreamer Instance { get; private set; }
        /// <summary>True when the ground under the player is there.</summary>
        public bool Ready { get; private set; }
        /// <summary>The square he is in is there, and none is on its way in or out.</summary>
        public bool Settled => Ready && _busy == null;
        public Vector2 Corner => _corner; public float Size => _size; public Vector2 Extent => new Vector2(_across * _size, _along * _size);
        /// <summary>Further squares to load than graphics alone would; tests set 0 to have only what is under the player.</summary>
        public float? ReachOverride { get; set; }

        readonly HashSet<int> _here = new HashSet<int>(); AsyncOperation _busy; int _busyWith; bool _coming, _holding; readonly HashSet<Vehicles.VehicleController> _waiting = new HashSet<Vehicles.VehicleController>();

        public void Configure(Vector2 corner, float size, int across, int along, bool[] exists, GameObject[] farAway) { _corner = corner; _size = size; _across = across; _along = along; _exists = exists; _farAway = farAway; }

        public static string SceneOf(int x, int z) => $"Tile_{x}_{z}";
        (int x, int z) Square(Vector3 at) => (Mathf.FloorToInt((at.x - _corner.x) / _size), Mathf.FloorToInt((at.z - _corner.y) / _size));
        int Index(int x, int z) => x < 0 || z < 0 || x >= _across || z >= _along ? -1 : z * _across + x;

        /// <summary>Whether the square a place is in is loaded (or there is none there to load).</summary>
        /// <summary>Whether the place lies in a square that was built.</summary>
        public bool Exists(Vector3 at) { (int x, int z) = Square(at); int i = Index(x, z); return i >= 0 && _exists[i]; }
        public bool IsLoaded(Vector3 at) { (int x, int z) = Square(at); int i = Index(x, z); return i < 0 || !_exists[i] || _here.Contains(i); }

        void Awake()
        {
            Instance = this; for (int s = 0; s < SceneManager.sceneCount; s++) Note(SceneManager.GetSceneAt(s).name);        // the editor may have squares open already
            Hold(true);
        }

        // A vehicle he has driven is moved out of its square and stays in the world for good (PlayerSession.Take). The square's file still holds it, so each time the
        // square came back it brought the same vehicle again: a second auto standing inside the first. Every vehicle of a square is therefore known by its place
        // in the square's file, and one that was taken is left out when the square is loaded again.
        readonly Dictionary<Vehicles.VehicleController, string> _from = new Dictionary<Vehicles.VehicleController, string>(); readonly HashSet<string> _taken = new HashSet<string>(); readonly List<Vehicles.VehicleController> _dead = new List<Vehicles.VehicleController>();

        void Arrived(Scene square)
        {
            if (!square.IsValid() || !square.isLoaded) return; foreach (var v in _from.Keys) if (!v) _dead.Add(v); foreach (var v in _dead) _from.Remove(v); _dead.Clear(); int n = 0;
            foreach (GameObject root in square.GetRootGameObjects()) foreach (var v in root.GetComponentsInChildren<Vehicles.VehicleController>(true))
            {
                string key = square.name + "/" + n++; if (_taken.Contains(key)) { v.gameObject.SetActive(false); Destroy(v.gameObject); } else _from[v] = key;
            }
        }

        /// <summary>Tell the world that this vehicle now goes where the player goes: its square will not bring it again.</summary>
        public void Took(Vehicles.VehicleController vehicle) { if (vehicle && _from.TryGetValue(vehicle, out string key)) { _taken.Add(key); _from.Remove(vehicle); } }

        void OnDestroy() { if (Instance == this) Instance = null; if (_holding) Time.timeScale = 1f; }

        void Note(string scene) { string[] p = scene.Split('_'); if (p.Length == 3 && p[0] == "Tile" && int.TryParse(p[1], out int x) && int.TryParse(p[2], out int z) && Index(x, z) is >= 0 and var i) { _here.Add(i); Stand(i, false); Arrived(SceneManager.GetSceneByName(scene)); } }
        public void ShowStandIn(int x, int z, bool shown) { int i = Index(x, z); if (i >= 0) Stand(i, shown); }
        void Stand(int i, bool shown) { if (i < _farAway.Length && _farAway[i]) _farAway[i].SetActive(shown); }

        // The world waits; a menu that is open keeps it waiting for its own reasons.
        void Hold(bool on) { if (on == _holding) return; _holding = on; if (on) Time.timeScale = 0f; else if (!GameState.MenuOpen) Time.timeScale = 1f; }

        void Update()
        {
            Vector3 at = Where(); Ready = IsLoaded(at); KeepVehicles(); Hold(!Ready); if (Ready == false && !GameState.MenuOpen) Time.timeScale = 0f;
            if (_busy != null)
            {
                if (!_busy.isDone) return;
                if (_coming) { _here.Add(_busyWith); Stand(_busyWith, false); Terrain.SetConnectivityDirty(); Arrived(SceneManager.GetSceneByName(SceneOf(_busyWith % _across, _busyWith / _across))); } else Resources.UnloadUnusedAssets(); _busy = null;
            }
            // The nearest square that is wanted and not here, or else one that is no longer wanted: one thing at a time.
            float reach = ReachOverride ?? Reach[Rendering.QualityLevels.Instance ? (int)Rendering.QualityLevels.Instance.Current : 1], nearest = reach; int next = -1, gone = -1; float furthest = reach + Keep;
            for (int z = 0; z < _along; z++)
                for (int x = 0; x < _across; x++)
                {
                    int i = Index(x, z); if (!_exists[i]) continue; float dx = Mathf.Max(0f, Mathf.Max(_corner.x + x * _size - at.x, at.x - _corner.x - (x + 1) * _size)), dz = Mathf.Max(0f, Mathf.Max(_corner.y + z * _size - at.z, at.z - _corner.y - (z + 1) * _size)), away = Mathf.Sqrt(dx * dx + dz * dz);
                    if (!_here.Contains(i)) { if (away <= nearest) { nearest = away; next = i; } } else if (away > furthest) { furthest = away; gone = i; }
                }
            if (next >= 0) { _busyWith = next; _coming = true; _busy = SceneManager.LoadSceneAsync(SceneOf(next % _across, next / _across), LoadSceneMode.Additive); if (_busy == null) { _exists[next] = false; Debug.LogError("Missing square " + SceneOf(next % _across, next / _across)); } }
            else if (gone >= 0) { _busyWith = gone; _coming = false; Stand(gone, true); _here.Remove(gone); _busy = SceneManager.UnloadSceneAsync(SceneOf(gone % _across, gone / _across)); }
        }

        // A vehicle left where the ground is no longer loaded waits there instead of falling through the world.
        void KeepVehicles()
        {
            foreach (Vehicles.VehicleController v in Vehicles.VehicleController.All)
            {
                if (!v) continue; bool ground = IsLoaded(v.transform.position); if (ground != _waiting.Contains(v)) continue; var body = v.GetComponent<Rigidbody>();
                if (!ground) { if (!body.isKinematic) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; body.isKinematic = true; _waiting.Add(v); } } else { body.isKinematic = false; _waiting.Remove(v); }
            }
        }

        static Vector3 Where()
        {
            Camera eye = Camera.main; PlayerSession player = PlayerSession.Instance; DevTools.GodMode god = eye ? eye.GetComponent<DevTools.GodMode>() : null;
            return god && god.Active && eye ? eye.transform.position : player ? player.transform.position : eye ? eye.transform.position : Vector3.zero;
        }
    }
}
