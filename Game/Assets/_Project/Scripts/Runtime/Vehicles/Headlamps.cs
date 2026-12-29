using System.Collections.Generic;
using Idukki.Controls;
using Idukki.Player;
using Idukki.World;
using UnityEngine;

namespace Idukki.Vehicles
{
    /// <summary>
    /// The lamps of a vehicle. Drivers switch them on when it gets dark; the player's come on by themselves too, until he uses the switch. Both head lamps are one light, thrown forward and a little down;
    /// the glass glows on every vehicle, but only the nearest ones light the road. The tail lamps burn with them and brighter on the brake.
    /// </summary>
    [RequireComponent(typeof(VehicleController))]
    public sealed class Headlamps : MonoBehaviour
    {
        public static readonly List<Headlamps> All = new List<Headlamps>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => All.Clear();
        static readonly int Emission = Shader.PropertyToID("_EmissionColor"); static readonly int[] Most = { 1, 1, 4, 6, 8 };

        [System.Serializable] public struct Glass { public Renderer Of; public int Part; public bool Tail; }
        [SerializeField] Glass[] _glass = new Glass[0]; [SerializeField] Vector3 _at; [SerializeField] float _strength = 1f;

        VehicleController _vehicle; VehicleDamage _damage; MaterialPropertyBlock _look; float _head = -1f, _tail = -1f; bool? _switch; bool _wasDark;
        public Light Light { get; private set; }
        public bool On { get; private set; }
        public static bool AnyOn { get { foreach (Headlamps h in All) if (h.On) return true; return false; } }

        public void Configure(Glass[] glass, Vector3 at, float strength) { _glass = glass; _at = at; _strength = strength; }

        void Awake() { _vehicle = GetComponent<VehicleController>(); _damage = GetComponent<VehicleDamage>(); }
        void OnEnable() => All.Add(this);
        void OnDisable() { All.Remove(this); if (Light) Light.enabled = false; }

        void Update()
        {
            bool dark = Daylight.Dark > (_wasDark ? 0.25f : 0.35f), mine = PlayerSession.Instance && PlayerSession.Instance.Vehicle == _vehicle && PlayerSession.Instance.Current == PlayerSession.Mode.Driving; if (dark != _wasDark) { _wasDark = dark; _switch = null; }
            if (mine && GameControls.Instance.Lamps.WasPressedThisFrame()) _switch = !On; bool dead = _damage && _damage.Wrecked || _vehicle.Drowned; On = !dead && (_switch ?? dark && _vehicle.Occupied);
            float head = On ? 1f : 0f, tail = On ? _vehicle.Braking ? 1f : 0.35f : _vehicle.Braking && _vehicle.Occupied && !dead ? 0.8f : 0f;
            if (head != _head || tail != _tail) { _head = head; _tail = tail; _look ??= new MaterialPropertyBlock(); foreach (Glass g in _glass) if (g.Of) { g.Of.GetPropertyBlock(_look, g.Part); _look.SetColor(Emission, g.Tail ? new Color(3.2f, 0.10f, 0.05f) * tail : head > 0f ? new Color(7f, 6.4f, 5.0f) : new Color(0.25f, 0.24f, 0.20f)); g.Of.SetPropertyBlock(_look, g.Part); } }
            bool lights = On && (mine || Near()); if (lights && !Light) { var go = new GameObject("Beam"); go.transform.SetParent(transform, false); go.transform.localPosition = _at + new Vector3(0f, 0.55f, 0.35f); go.transform.localRotation = Quaternion.Euler(3.2f, 0f, 0f);          // a little higher than the glass: grazing light from lamp height hardly shows on tar
                 Light = go.AddComponent<Light>(); Light.type = LightType.Spot; Light.range = 75f; Light.spotAngle = 56f; Light.innerSpotAngle = 8f; Light.color = new Color(1f, 0.93f, 0.80f); Light.shadows = LightShadows.None; Light.renderMode = LightRenderMode.ForcePixel; }
            if (Light) { Light.enabled = lights; Light.intensity = 1500f * _strength * Mathf.Lerp(0.25f, 1f, Daylight.Dark); }
        }

        // Among the so many nearest to the camera that are on.
        bool Near()
        {
            Camera eye = Camera.main; if (!eye) return false; float own = (transform.position - eye.transform.position).sqrMagnitude; if (own > 120f * 120f) return false; int before = 0, most = Most[Rendering.QualityLevels.Instance ? (int)Rendering.QualityLevels.Instance.Current : 2]; foreach (Headlamps h in All) if (h != this && h.On && (h.transform.position - eye.transform.position).sqrMagnitude < own && ++before >= most) return false; return before < most;
        }
    }
}
