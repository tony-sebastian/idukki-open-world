using System.IO;
using Idukki.Editor.Art;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Idukki.Editor.World
{
    public static partial class SkyAndLighting
    {
        sealed class SkyWork
        {
            readonly string _gen;
            SphericalHarmonicsL2 _probe;
            Light _sun;
            VolumeProfile _profile;

            public SkyWork(string gen)
            {
                _gen = gen;
            }

            public Light Run()
            {
                MakeSky();
                SetSun();
                return MakeVolume();
            }

            void MakeSky()
            {
                _info = JsonUtility.FromJson<SkyInfo>(File.ReadAllText(SkyJson));
                AssetDatabase.CreateFolder(_gen, "Sky");
                var sky = new Material(Shader.Find("OpenWorld/Sky"));
                sky.SetTexture("_MainTex", MaterialLibrary.Load<Texture2D>(SkyHdr));
                sky.SetFloat("_Exposure", SkyExposure);
                var at = new Vector3(_info.sunDirection[0], _info.sunDirection[1], _info.sunDirection[2]).normalized;
                sky.SetVector("_PhotoSun", at);
                AssetDatabase.CreateAsset(sky, _gen + "/Sky/M_Sky_PartlyCloudy.mat");
                RenderSettings.skybox = sky;
                _probe = Build(1f);
                var res = new Color[2];
                _probe.Evaluate(new[] { Vector3.up, Vector3.down }, res);
                if (res[1].grayscale > res[0].grayscale)
                {
                    _probe = Build(-1f); // make sure "up" is the bright side whatever the API's direction convention
                }

                // Reflections: a convolved cubemap copy of the same sky.
                string cubePath = _gen + "/Sky/HDRCube_PartlyCloudy.hdr";
                File.Copy(SkyHdr, cubePath, true);
                AssetDatabase.ImportAsset(cubePath, ImportAssetOptions.ForceUpdate);
                RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
                RenderSettings.customReflectionTexture = AssetDatabase.LoadAssetAtPath<Cubemap>(cubePath);
            }

            void SetSun()
            {
                var sunDir = new Vector3(_info.sunDirection[0], _info.sunDirection[1], _info.sunDirection[2]).normalized;
                _sun = new GameObject("Sun").AddComponent<Light>();
                _sun.type = LightType.Directional;
                _sun.transform.rotation = Quaternion.LookRotation(-sunDir);
                _sun.color = new Color(_info.sunColor[0], _info.sunColor[1] * 0.97f, _info.sunColor[2] * 0.90f);
                _sun.intensity = 1.9f;
                _sun.shadows = LightShadows.Soft;
                _sun.shadowStrength = 0.92f;
                _sun.shadowBias = 0.04f;
                _sun.shadowNormalBias = 0.5f;
                RenderSettings.sun = _sun;
                RenderSettings.fog = false;
                ApplySkyLight(_probe, _sun.gameObject);

                TuneRenderPipeline();
                TuneForPhones();
            }

            Light MakeVolume()
            {
                _profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(_profile, _gen + "/Sky/VP_World.asset");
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
                EditorUtility.SetDirty(_profile);
                var vol = new GameObject("Global Volume").AddComponent<Volume>();
                vol.isGlobal = true;
                vol.sharedProfile = _profile;
                return _sun;
            }

            // Ambient light: integrate the sky (sun removed) into spherical harmonics. Equivalent directional light for a patch = radiance * solidAngle / pi.
            static SphericalHarmonicsL2 Build(float sign)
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

            T Add<T>()
                where T : VolumeComponent
            {
                var c = _profile.Add<T>(true);
                AssetDatabase.AddObjectToAsset(c, _profile);
                return c;
            }
        }
    }
}
