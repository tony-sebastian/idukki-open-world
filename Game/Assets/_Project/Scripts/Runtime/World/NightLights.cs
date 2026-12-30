using System;
using System.Collections.Generic;
using Idukki.Rendering;
using Idukki.Rules.World;
using Idukki.Vehicles;
using UnityEngine;

namespace Idukki.World
{
    /// <summary>
    /// The lamps of the evening. What glows (street lamps' heads, shop boards, the goods in lit shops) are materials shared by the whole world, turned up together. Real light is dear, so a few lights go with the player and are
    /// always at the nearest street lamps and open shops; one that is given a new place goes out first and comes up there. The same lamps are handed to the shaders of leaves and grass.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class NightLights : MonoBehaviour
    {
        [Serializable] public struct Glowing { public Material Material; public Color Full, Day; }
        sealed class Lamp { public Light Light; public Component At; public float Up; }

        const int ToShaders = 10;          // how many, which and how bright: Rules/World/EveningLamps
        static readonly int Emission = Shader.PropertyToID("_EmissionColor"), AtId = Shader.PropertyToID("_LampAt"), WayId = Shader.PropertyToID("_LampWay"), GlowId = Shader.PropertyToID("_LampGlow"), CountId = Shader.PropertyToID("_LampCount");

        [SerializeField] Glowing[] _glowing = new Glowing[0];
        readonly List<Lamp> _lamps = new List<Lamp>(); readonly List<(float far, Component at)> _near = new List<(float, Component)>(); readonly HashSet<Component> _wanted = new HashSet<Component>(); readonly Vector4[] _at = new Vector4[ToShaders], _way = new Vector4[ToShaders], _glow = new Vector4[ToShaders]; readonly List<Light> _shine = new List<Light>(); float _wait, _shown = -1f;

        public static NightLights Instance { get; private set; }
        /// <summary>Lights burning at street lamps and shops now.</summary>
        public int Burning { get { int n = 0; foreach (Lamp l in _lamps) if (l.Light.enabled) n++; return n; } }
        public void Configure(Glowing[] glowing) => _glowing = glowing;

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; foreach (Glowing g in _glowing) if (g.Material) g.Material.SetColor(Emission, g.Day); Shader.SetGlobalFloat(CountId, 0f); }

        void LateUpdate()
        {
            float dark = Daylight.Dark, dt = Time.deltaTime; Camera eye = Camera.main; if (!eye) return; if (Mathf.Abs(dark - _shown) > 0.01f) { _shown = dark; foreach (Glowing g in _glowing) if (g.Material) g.Material.SetColor(Emission, Color.Lerp(g.Day, g.Full, dark)); }
            Vector3 me = eye.transform.position; if ((_wait -= dt) <= 0f) { _wait = EveningLamps.LooksEvery; Share(me, EveningLamps.Wanted(dark, QualityLevels.Instance ? (int)QualityLevels.Instance.Current : 2)); }
            foreach (Lamp l in _lamps)
            {
                bool stays = l.At && _wanted.Contains(l.At); l.Up = EveningLamps.Up(l.Up, stays, dt); if (!stays && l.Up <= 0f) l.At = null; float far = l.At ? Vector3.Distance(l.Light.transform.position, me) : 999f; l.Light.intensity = EveningLamps.Strength(l.At is StreetLamp, dark, l.Up, far); l.Light.enabled = l.At && l.Light.intensity > EveningLamps.Faintest;
            }
            Hand(me, dark);
        }

        void Share(Vector3 me, int most)
        {
            _near.Clear(); if (most > 0) { foreach (StreetLamp s in StreetLamp.All) Add(s, s.transform.position, false); foreach (Shop s in Shop.All) Add(s, s.transform.position, true); } void Add(Component c, Vector3 at, bool shop) { float d = EveningLamps.CountsAs((at - me).magnitude, shop); if (d < EveningLamps.Reach) _near.Add((d, c)); }
            _near.Sort((a, b) => a.far.CompareTo(b.far)); _wanted.Clear(); for (int i = 0; i < Mathf.Min(most, _near.Count); i++) _wanted.Add(_near[i].at);
            foreach (Component c in _wanted) { bool has = false; foreach (Lamp l in _lamps) if (l.At == c) { has = true; break; } if (has) continue; Lamp free = null; foreach (Lamp l in _lamps) if (!l.At) { free = l; break; } if (free == null) { if (_lamps.Count >= EveningLamps.MostMade) continue; free = Make(); } Put(free, c); }
        }

        Lamp Make() { var go = new GameObject("Night light"); go.transform.SetParent(transform, false); Light l = go.AddComponent<Light>(); l.shadows = LightShadows.None; l.enabled = false; l.renderMode = LightRenderMode.ForcePixel; var made = new Lamp { Light = l }; _lamps.Add(made); return made; }

        static void Put(Lamp l, Component c)
        {
            l.At = c; l.Up = 0f; if (c is StreetLamp s) { l.Light.type = LightType.Spot; l.Light.spotAngle = 146f; l.Light.innerSpotAngle = 60f; l.Light.range = 24f; l.Light.color = new Color(1f, 0.86f, 0.66f); l.Light.transform.SetPositionAndRotation(s.Head, Quaternion.LookRotation(Vector3.down, s.transform.forward)); }
            else { var shop = (Shop)c; l.Light.type = LightType.Point; l.Light.range = 9.5f; l.Light.color = new Color(1f, 0.93f, 0.80f); Transform k = shop.Keeper ? shop.Keeper : shop.transform; l.Light.transform.position = k.position + Vector3.up * 2.3f + k.forward * 1.9f; }
        }

        void Hand(Vector3 me, float dark)
        {
            int n = 0; if (dark > EveningLamps.DarkEnough || Headlamps.AnyOn) { _shine.Clear(); foreach (Headlamps h in Headlamps.All) if (h.Light && h.Light.enabled) _shine.Add(h.Light); foreach (Lamp l in _lamps) if (l.Light.enabled) _shine.Add(l.Light); _shine.Sort((a, b) => (a.transform.position - me).sqrMagnitude.CompareTo((b.transform.position - me).sqrMagnitude)); }
            else _shine.Clear(); foreach (Light l in _shine)
            {
                if (n == ToShaders) break; bool spot = l.type == LightType.Spot; Vector3 p = l.transform.position, w = l.transform.forward; Color c = l.color.linear * (l.range > 60f ? l.intensity * 0.55f : l.intensity); float outer = Mathf.Cos(l.spotAngle * 0.5f * Mathf.Deg2Rad), inner = Mathf.Cos(l.innerSpotAngle * 0.5f * Mathf.Deg2Rad);
                _at[n] = new Vector4(p.x, p.y, p.z, 1f / (l.range * l.range)); _way[n] = new Vector4(w.x, w.y, w.z, spot ? outer : -2f); _glow[n] = new Vector4(c.r, c.g, c.b, 1f / Mathf.Max(0.001f, inner - outer)); n++;
            }
            Shader.SetGlobalFloat(CountId, n); if (n == 0) return; Shader.SetGlobalVectorArray(AtId, _at); Shader.SetGlobalVectorArray(WayId, _way); Shader.SetGlobalVectorArray(GlowId, _glow);
        }
    }
}
