using System;
using System.Collections.Generic;
using System.Linq;
using OpenWorld.Core;
using OpenWorld.Rules.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>
    /// The lamps of the evening. What glows (street lamps' heads, shop boards, the goods in lit shops) are materials shared by the whole world, turned up
    /// together. Real light is dear, so a few lights go with the player and are always at the nearest street lamps and open shops: which, and how bright,
    /// is the rule's (Rules/World: LightRound, EveningLamps). The same lamps are handed to the shaders of leaves and grass.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed partial class NightLights : MonoBehaviour
    {
        const int ToShaders = 10;
        const float HeadlampRange = 60f; // a light that reaches further than this is a head lamp

        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        static readonly int AtId = Shader.PropertyToID("_LampAt");
        static readonly int WayId = Shader.PropertyToID("_LampWay");
        static readonly int GlowId = Shader.PropertyToID("_LampGlow");
        static readonly int CountId = Shader.PropertyToID("_LampCount");

        [SerializeField]
        Glowing[] _glowing = Array.Empty<Glowing>();

        readonly LightRound<Component> _round = new LightRound<Component>();
        readonly List<Light> _lights = new List<Light>();
        readonly List<int> _moves = new List<int>();
        readonly List<Light> _shine = new List<Light>();
        readonly Vector4[] _at = new Vector4[ToShaders];
        readonly Vector4[] _way = new Vector4[ToShaders];
        readonly Vector4[] _glow = new Vector4[ToShaders];
        Comparison<Light> _nearestFirst;

        /// <summary>Lamps that go about; each says itself when it is there.</summary>
        [AutoStaticsCleanup]
        public static readonly List<IMovableLights> Movable = new List<IMovableLights>();

        Vector3 _me;
        float _wait;
        float _shown = -1f;

        [AutoStaticsCleanup]
        public static NightLights Instance { get; private set; }

        /// <summary>Lights burning at street lamps and shops now.</summary>
        public int Burning => _lights.Count(l => l.enabled);

        public void Configure(Glowing[] glowing) => _glowing = glowing;

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            Glow(0f);
            Shader.SetGlobalFloat(CountId, 0f);
        }

        void LateUpdate()
        {
            Camera eye = Camera.main;
            if (!eye)
            {
                return;
            }

            float dark = Daylight.Dark;
            if (Mathf.Abs(dark - _shown) > 0.01f)
            {
                Glow(dark);
            }

            Vector3 me = eye.transform.position;
            _wait -= Time.deltaTime;
            if (_wait <= 0f)
            {
                Share(me, dark);
            }

            _round.Step(Time.deltaTime);
            for (int i = 0; i < _round.Places.Count; i++)
            {
                Burn(i, me, dark);
            }

            Hand(me, dark);
        }

        void Glow(float dark)
        {
            _shown = dark;
            foreach (Glowing g in _glowing.Where(g => g.Material))
            {
                g.Material.SetColor(Emission, Color.Lerp(g.Day, g.Full, dark));
            }
        }

        void Share(Vector3 me, float dark)
        {
            _wait = EveningLamps.LooksEvery;
            foreach (StreetLamp s in StreetLamp.All)
            {
                _round.Tell(s, EveningLamps.CountsAs(Vector3.Distance(s.transform.position, me), false));
            }

            foreach (HangingLamp s in HangingLamp.All)
            {
                _round.Tell(s, EveningLamps.CountsAs(Vector3.Distance(s.transform.position, me), true));
            }

            _round.Share(EveningLamps.Wanted(dark, Drawn.Level ?? 2));
        }

        void Burn(int i, Vector3 me, float dark)
        {
            LightRound<Component>.Place place = _round.Places[i];
            if (i >= _lights.Count)
            {
                Make();
            }

            Light light = _lights[i];
            light.enabled = false;
            if (!place.Lamp)
            {
                return; // it stands at none, or its square of the world has gone
            }

            if (_moves[i] != place.Moves)
            {
                Move(light, place.Lamp);
            }

            _moves[i] = place.Moves;
            float kind = place.Lamp is HangingLamp lamp ? ShopLamp.Strength(lamp.Kind) : 1f;
            light.intensity =
                kind * EveningLamps.Strength(place.Lamp is StreetLamp, dark, place.Up, Vector3.Distance(light.transform.position, me));
            light.enabled = light.intensity > EveningLamps.Faintest;
        }

        void Make()
        {
            var go = new GameObject("Night light");
            go.transform.SetParent(transform, false);
            var light = go.AddComponent<Light>();
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
            _lights.Add(light);
            _moves.Add(0);
        }

        static void Move(Light light, Component lamp)
        {
            if (lamp is StreetLamp street)
            {
                light.type = LightType.Spot;
                light.spotAngle = 146f;
                light.innerSpotAngle = 60f;
                light.range = 24f;
                light.color = new Color(1f, 0.86f, 0.66f);
                light.transform.SetPositionAndRotation(street.Head, Quaternion.LookRotation(Vector3.down, street.transform.forward));
                return;
            }

            light.type = LightType.Point;
            light.range = 9.5f;
            light.color = ShopLamp.Colour(((HangingLamp)lamp).Kind).ToColour();
            light.transform.position = lamp.transform.position + Vector3.down * 0.12f; // under the glass, or its own holder is all it lights
        }

        // The nearest lights that shine now, head lamps too, for the leaves and the grass.
        void Hand(Vector3 me, float dark)
        {
            _shine.Clear();
            if (dark > EveningLamps.DarkEnough || Movable.Exists(m => m.Shines))
            {
                _shine.AddRange(_lights); // every picture: nothing here may make garbage
                foreach (IMovableLights m in Movable)
                {
                    m.Tell(_shine);
                }

                _shine.RemoveAll(l => !l || !l.enabled);
                _me = me;
                _shine.Sort(
                    _nearestFirst ??= (a, b) =>
                        (a.transform.position - _me).sqrMagnitude.CompareTo((b.transform.position - _me).sqrMagnitude)
                );
            }

            int n = Mathf.Min(ToShaders, _shine.Count);
            for (int i = 0; i < n; i++)
            {
                Describe(_shine[i], i);
            }

            Shader.SetGlobalFloat(CountId, n);
            if (n == 0)
            {
                return;
            }

            Shader.SetGlobalVectorArray(AtId, _at);
            Shader.SetGlobalVectorArray(WayId, _way);
            Shader.SetGlobalVectorArray(GlowId, _glow);
        }

        void Describe(Light l, int n)
        {
            Vector3 p = l.transform.position;
            Vector3 w = l.transform.forward;
            Color c = l.color.linear * (l.range > HeadlampRange ? l.intensity * 0.55f : l.intensity);
            float outer = Mathf.Cos(l.spotAngle * 0.5f * Mathf.Deg2Rad);
            float inner = Mathf.Cos(l.innerSpotAngle * 0.5f * Mathf.Deg2Rad);
            _at[n] = new Vector4(p.x, p.y, p.z, 1f / (l.range * l.range));
            _way[n] = new Vector4(w.x, w.y, w.z, l.type == LightType.Spot ? outer : -2f);
            _glow[n] = new Vector4(c.r, c.g, c.b, 1f / Mathf.Max(0.001f, inner - outer));
        }

        [Serializable]
        public struct Glowing
        {
            public Material Material;
            public Color Full;
            public Color Day;
        }
    }
}
