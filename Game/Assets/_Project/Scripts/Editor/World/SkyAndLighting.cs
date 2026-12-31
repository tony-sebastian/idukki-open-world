using System;
using System.IO;
using Idukki.Editor.Art;
using Idukki.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Idukki.Editor.World
{
    /// <summary>Photographed sky, sun matched to it, ambient light computed from it, reflections, haze, and film-style post-processing.</summary>
    public static class SkyAndLighting
    {
        [Serializable]
        sealed class SkyInfo
        {
            public float[] sunDirection;
            public float[] sunColor;
            public float[] radiance;
            public float[] horizonColor;
            public float[] zenithColor;
            public int gridWidth;
            public int gridHeight;
        }

        const string SkyHdr = MaterialLibrary.PolyHaven + "Sky/HDR_PartlyCloudy.hdr";
        const string SkyJson = "Assets/_Project/Art/Environment/SkyInfo_PartlyCloudy.json";
        static SkyInfo _info;
        const float SkyExposure = 1.15f; // applied to the visible sky and to the ambient light taken from it

        public static Light Apply(string gen)
        {
            _info = JsonUtility.FromJson<SkyInfo>(File.ReadAllText(SkyJson));
            AssetDatabase.CreateFolder(gen, "Sky");
            var sky = new Material(Shader.Find("Idukki/Sky"));
            sky.SetTexture("_MainTex", MaterialLibrary.Load<Texture2D>(SkyHdr));
            sky.SetFloat("_Exposure", SkyExposure);
            var at = new Vector3(_info.sunDirection[0], _info.sunDirection[1], _info.sunDirection[2]).normalized;
            sky.SetVector("_PhotoSun", at);
            AssetDatabase.CreateAsset(sky, gen + "/Sky/M_Sky_PartlyCloudy.mat");
            RenderSettings.skybox = sky;

            // Ambient light: integrate the sky (sun removed) into spherical harmonics. Equivalent directional light for a patch = radiance * solidAngle / pi.
            SphericalHarmonicsL2 Build(float sign)
            {
                var sh = new SphericalHarmonicsL2();
                int w = _info.gridWidth;
                int h = _info.gridHeight;
                for (int r = 0; r < h; r++)
                {
                    for (int c = 0; c < w; c++)
                    {
                        float u = (c + 0.5f) / w;
                        float v = 1f - (r + 0.5f) / h;
                        float lon = (0.5f - u) * 2f * Mathf.PI;
                        float th = (1f - v) * Mathf.PI;
                        int i = (r * w + c) * 3;
                        var dir = new Vector3(Mathf.Sin(th) * Mathf.Cos(lon), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(lon));
                        float solid = (2f * Mathf.PI / w) * (Mathf.PI / h) * Mathf.Sin(th);
                        sh.AddDirectionalLight(
                            dir * sign,
                            new Color(_info.radiance[i], _info.radiance[i + 1], _info.radiance[i + 2]) * SkyExposure,
                            solid / Mathf.PI
                        );
                    }
                }

                return sh;
            }
            var probe = Build(1f);
            var res = new Color[2];
            probe.Evaluate(new[] { Vector3.up, Vector3.down }, res);
            if (res[1].grayscale > res[0].grayscale)
            {
                probe = Build(-1f); // make sure "up" is the bright side whatever the API's direction convention
            }

            // Reflections: a convolved cubemap copy of the same sky.
            string cubePath = gen + "/Sky/HDRCube_PartlyCloudy.hdr";
            File.Copy(SkyHdr, cubePath, true);
            AssetDatabase.ImportAsset(cubePath, ImportAssetOptions.ForceUpdate);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = AssetDatabase.LoadAssetAtPath<Cubemap>(cubePath);

            var sunDir = new Vector3(_info.sunDirection[0], _info.sunDirection[1], _info.sunDirection[2]).normalized;
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.LookRotation(-sunDir);
            sun.color = new Color(_info.sunColor[0], _info.sunColor[1] * 0.97f, _info.sunColor[2] * 0.90f);
            sun.intensity = 1.9f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.92f;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.5f;
            RenderSettings.sun = sun;
            RenderSettings.fog = false;
            ApplySkyLight(probe, sun.gameObject);

            TuneRenderPipeline();
            TuneForPhones();
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, gen + "/Sky/VP_World.asset");
            T Add<T>()
                where T : VolumeComponent
            {
                var c = profile.Add<T>(true);
                AssetDatabase.AddObjectToAsset(c, profile);
                return c;
            }
            Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var ca = Add<ColorAdjustments>();
            ca.postExposure.Override(0.22f);
            ca.contrast.Override(4f);
            ca.saturation.Override(-8f);
            var wb = Add<WhiteBalance>();
            wb.temperature.Override(6f);
            var bloom = Add<Bloom>();
            bloom.threshold.Override(1.1f);
            bloom.intensity.Override(0.22f);
            bloom.scatter.Override(0.65f);
            Add<Vignette>().intensity.Override(0.18f);
            EditorUtility.SetDirty(profile);
            var vol = new GameObject("Global Volume").AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
            return sun;
        }

        /// <summary>
        /// Light from the whole sky, as a three-colour gradient taken from the photographed sky: zenith, horizon, and the green-brown light
        /// that bounces up off sunlit ground. Gradient ambient needs no lighting bake, so it is the same in the editor, in previews and in builds.
        /// Without it everything the sun does not reach renders black.
        /// </summary>
        static void ApplySkyLight(SphericalHarmonicsL2 probe, GameObject host)
        {
            var dirs = new[] { Vector3.up, Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
            var e = new Color[5];
            probe.Evaluate(dirs, e);
            // Hue from the sky photograph, strength set against the sun (1.9): open shade about half as bright as sunlit ground, as under a bright tropical
            // sky; less, and a wood of dark trees turns black.
            Color Lum(Color c, float y) => c * (y / Mathf.Max(0.001f, c.r * 0.2126f + c.g * 0.7152f + c.b * 0.0722f));
            // Half the photograph's blue: fully blue shade turns white walls and paint lilac, which the eye (and a camera's white balance) never shows.
            Color Soften(Color c) => Color.Lerp(new Color(1f, 1f, 1f) * (c.r * 0.2126f + c.g * 0.7152f + c.b * 0.0722f), c, 0.5f);
            Color sky = Soften(Lum(e[0], 0.92f));
            Color horizon = Soften(Lum(e[1] + e[2] + e[3] + e[4], 0.72f));
            Color ground = new Color(0.40f, 0.38f, 0.26f);
            Debug.Log($"Sky light: sky {sky} horizon {horizon} ground {ground}");
            sky.a = horizon.a = ground.a = 1f;
            host.AddComponent<EnvironmentLighting>().Configure(sky, horizon, ground);
        }

        /// <summary>Aerial haze: distant ridges fade towards the sky's horizon colour, which is what gives hills their sense of distance.</summary>
        public static void EnableHaze(float halfVisibilityMetres)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.8326f / halfVisibilityMetres;
            RenderSettings.fogColor = new Color(_info.horizonColor[0], _info.horizonColor[1], _info.horizonColor[2]) * 1.05f;
        }

        static void TuneRenderPipeline()
        {
            var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/Settings/PC_RPAsset.asset");
            if (asset == null)
            {
                return;
            }

            var so = new SerializedObject(asset);
            void F(string n, float v)
            {
                var p = so.FindProperty(n);
                if (p != null)
                {
                    p.floatValue = v;
                }
            }
            void I(string n, int v)
            {
                var p = so.FindProperty(n);
                if (p != null)
                {
                    p.intValue = v;
                }
            }
            F("m_ShadowDistance", 240f);
            I("m_MainLightShadowmapResolution", 4096);
            I("m_ShadowCascadeCount", 4);
            I("m_SoftShadowsSupported", 1);
            I("m_SupportsHDR", 1);
            // Features this game does not use yet. Turning one off makes URP leave its shader variants out of the build, which is most of
            // the build time. Each line names what brings it back: switch it on when that arrives (list kept in the project skill).
            I("m_AdditionalLightShadowsSupported", 0); // shadows from lights other than the sun: headlights, street lamps
            I("m_SupportsLightCookies", 0); // patterned lights (projected textures)
            // Light layers stay on: switching them off moves shadow and foliage edges by a few grey levels (measured), so it is not a free saving.
            I("m_MixedLightingSupported", 0); // baked lighting mixed with realtime
            I("m_ReflectionProbeBlending", 0);
            I("m_ReflectionProbeBoxProjection", 0); // placed reflection probes (interiors, wet streets)
            I("m_SupportsTerrainHoles", 0); // caves and tunnels cut through terrain
            I("m_EnableLODCrossFade", 0); // dithered fading between tree detail levels
            so.FindProperty("m_EnableLODCrossFade").boolValue = true; // one level of detail goes over into the next in scattered points
            var split = so.FindProperty("m_Cascade4Split");
            if (split != null)
            {
                split.vector3Value = new Vector3(0.05f, 0.15f, 0.42f);
            }
            // Second renderer for the low quality levels: forward rendering without ambient occlusion (QualityLevels switches the camera to it).
            var light = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/Settings/Mobile_Renderer.asset");
            var list = so.FindProperty("m_RendererDataList");
            if (light != null && list != null && list.arraySize == 1)
            {
                list.InsertArrayElementAtIndex(1);
                list.GetArrayElementAtIndex(1).objectReferenceValue = light;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        // What a phone draws with: no picture is carried out of the chip and back that need not be (docs/briefs/phone-pictures.md).
        static void TuneForPhones()
        {
            var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/Settings/Mobile_RPAsset.asset"));
            void Set(string name, int value) => so.FindProperty(name).intValue = value;
            Set("m_MainLightShadowmapResolution", 2048);
            Set("m_SoftShadowsSupported", 1);
            Set("m_SoftShadowQuality", 1);
            Set("m_AdditionalLightsPerObjectLimit", 2);
            foreach (
                string off in new[]
                {
                    "m_SupportsTerrainHoles",
                    "m_SupportsLightCookies",
                    "m_ReflectionProbeBlending",
                    "m_ReflectionProbeBoxProjection",
                    "m_MixedLightingSupported",
                }
            )
            {
                Set(off, 0);
            }

            // Never off: the build then leaves out the shaders' versions for it, and without them Unity draws every tree by itself (43 000 draws on a phone,
            // P-0067).
            Set("m_EnableLODCrossFade", 1);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(so.targetObject);
        }
    }
}
