using Idukki.Vehicles;
using Idukki.World;
using UnityEngine;

namespace Idukki.UI
{
    /// <summary>Development overlay: speed, altitude and nearest named place. Replaced by the real HUD later.</summary>
    public sealed class DevHud : MonoBehaviour
    {
        [SerializeField] VehicleController _vehicle;
        [SerializeField] float _seaLevelOffset;
        WorldPlace[] _places; GUIStyle _big, _small; string _nearest = ""; float _nextScan;

        public void Configure(VehicleController vehicle, float seaLevelOffset) { _vehicle = vehicle; _seaLevelOffset = seaLevelOffset; }

        void Start() { _places = FindObjectsByType<WorldPlace>(FindObjectsSortMode.None); }

        void Update()
        {
            if (!_vehicle || Time.time < _nextScan) return;
            _nextScan = Time.time + 0.5f; float best = float.MaxValue;
            foreach (var p in _places)
            {
                float d = (p.transform.position - _vehicle.transform.position).sqrMagnitude;
                if (d < best) { best = d; _nearest = p.DisplayName + "  (" + Mathf.RoundToInt(Mathf.Sqrt(d)) + " m)"; }
            }
        }

        void OnGUI()
        {
            if (!_vehicle || Core.GameState.MenuOpen) return;
            _big ??= new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            _small ??= new GUIStyle(GUI.skin.label) { fontSize = 15, normal = { textColor = Color.white } };
            GUI.Label(new Rect(20, 14, 900, 32), Mathf.RoundToInt(_vehicle.SpeedKmh) + " km/h    " + Mathf.RoundToInt(_vehicle.transform.position.y + _seaLevelOffset) + " m above sea level", _big);
            GUI.Label(new Rect(20, 46, 900, 26), "Near: " + _nearest, _small);
        }
    }
}
