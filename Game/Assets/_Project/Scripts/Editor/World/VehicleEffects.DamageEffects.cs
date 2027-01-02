using Idukki.Editor.Art;
using Idukki.Editor.Audio;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    public static partial class VehicleEffects
    {
        sealed class DamageEffects
        {
            readonly string _gen;
            Material _smoke;
            Material _flame;
            Material _blast;
            Material _shard;
            GameObject _root;

            public DamageEffects(string gen)
            {
                _gen = gen;
            }

            public void Run()
            {
                MakeMaterials();
                MakeSmokeAndFire();
                MakeBlast();
                MakeGlowAndSound();
            }

            void MakeMaterials()
            {
                _for = _gen;
                if (!AssetDatabase.IsValidFolder(_gen + "/Vehicles"))
                {
                    AssetDatabase.CreateFolder(_gen, "Vehicles");
                }

                _smoke = Sprite("M_FX_Smoke", "T_FX_Smoke", false, true);
                _flame = Sprite("M_FX_Flame", "T_FX_Flame", true);
                _blast = Sprite("M_FX_Blast", "T_FX_Blast", false);
                foreach (Material m in new[] { _smoke, _flame, _blast })
                {
                    AssetDatabase.CreateAsset(m, $"{_gen}/Vehicles/{m.name}.mat");
                }

                _burnt = MaterialLibrary.Plain("M_Vehicle_Burnt", new Color(0.022f, 0.019f, 0.017f), 0.12f);
                _shard = MaterialLibrary.Plain("M_FX_Shard", new Color(0.55f, 0.57f, 0.58f), 0.75f, 0.4f);

                Material clod = Sprite("M_FX_Mud", "T_FX_Spray", false, true);
                AssetDatabase.CreateAsset(clod, _gen + "/Vehicles/M_FX_Mud.mat");
                _mud = Spray(_gen, "Mud", clod, 260, 1f, 1f, new Color(0.17f, 0.095f, 0.055f, 1f));
                _dust = Spray(_gen, "Dust", _smoke, 120, -0.01f, 2.6f, new Color(0.62f, 0.40f, 0.26f, 0.42f));

                Material glow = Sprite("M_FX_Spark", "T_FX_Spray", true);
                AssetDatabase.CreateAsset(glow, _gen + "/Vehicles/M_FX_Spark.mat");
                _sparks = Spray(_gen, "Sparks", glow, 80, 0.9f, 1f, new Color(1f, 0.72f, 0.35f, 1f));
                _root = new GameObject("PF_FX_VehicleDamage");
            }

            void MakeSmokeAndFire()
            {
                ParticleSystem wisp = Part("Smoke", new Vector3(0f, 0.25f, 0f), _smoke, 3.4f, 0.9f, 1.5f, 90, 4, false);
                {
                    ParticleSystem.ShapeModule s = wisp.shape;
                    s.shapeType = ParticleSystemShapeType.Cone;
                    s.angle = 11f;
                    s.radius = 0.28f;
                }
                Grow(wisp, 0.45f, 2.6f);
                Fade(wisp, 0.12f);
                {
                    ParticleSystem.VelocityOverLifetimeModule drift = wisp.velocityOverLifetime;
                    drift.enabled = true;
                    drift.space = ParticleSystemSimulationSpace.World;
                    drift.x = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
                    drift.y = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
                    drift.z = new ParticleSystem.MinMaxCurve(0.1f, 0.35f);
                    ParticleSystem.RotationOverLifetimeModule turn = wisp.rotationOverLifetime;
                    turn.enabled = true;
                    turn.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
                }
                ParticleSystem fire = Part("Flames", new Vector3(0f, 0.15f, 0f), _flame, 0.95f, 1.5f, 0.7f, 40, 8, false);
                {
                    ParticleSystem.ShapeModule s = fire.shape;
                    s.shapeType = ParticleSystemShapeType.Box;
                    s.scale = new Vector3(0.9f, 0.7f, 0.1f);
                    ParticleSystem.MainModule m = fire.main;
                    m.startSize = new ParticleSystem.MinMaxCurve(0.9f, 1.9f);
                    m.startRotation = new ParticleSystem.MinMaxCurve(-0.16f, 0.16f);
                }
                Fade(fire, 0.2f, 0.85f);
                {
                    ParticleSystem.TextureSheetAnimationModule s = fire.textureSheetAnimation;
                    s.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 0.45f));
                    s.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.55f);
                }
            }

            void MakeBlast()
            {
                ParticleSystem ball = Part("Blast", Vector3.zero, _blast, 1.7f, 7f, 1.6f, 14, 8, true);
                {
                    ParticleSystem.MainModule m = ball.main;
                    m.loop = false;
                    m.duration = 1f;
                    m.startSize = new ParticleSystem.MinMaxCurve(5.5f, 9.5f);
                    m.startLifetime = new ParticleSystem.MinMaxCurve(1.3f, 2.1f);
                    m.startRotation = new ParticleSystem.MinMaxCurve(-3.1f, 3.1f);
                    ParticleSystem.EmissionModule e = ball.emission;
                    e.SetBursts(new[] { new ParticleSystem.Burst(0f, 7), new ParticleSystem.Burst(0.12f, 5) });
                    ParticleSystem.ShapeModule s = ball.shape;
                    s.shapeType = ParticleSystemShapeType.Hemisphere;
                    s.radius = 0.8f;
                }
                ParticleSystem cloud = Part("Cloud", Vector3.zero, _smoke, 5.5f, 4f, 2.4f, 26, 4, false);
                cloud.transform.SetParent(ball.transform, true);
                {
                    ParticleSystem.MainModule m = cloud.main;
                    m.loop = false;
                    m.duration = 1f;
                    m.startColor = new Color(0.09f, 0.085f, 0.08f, 0.85f);
                    m.startSize = new ParticleSystem.MinMaxCurve(2.5f, 5f);
                    m.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 4f);
                    m.startRotation = new ParticleSystem.MinMaxCurve(-3.1f, 3.1f);
                    ParticleSystem.EmissionModule e = cloud.emission;
                    e.SetBursts(new[] { new ParticleSystem.Burst(0.15f, 18) });
                    ParticleSystem.ShapeModule s = cloud.shape;
                    s.shapeType = ParticleSystemShapeType.Hemisphere;
                    s.radius = 1f;
                    ParticleSystem.LimitVelocityOverLifetimeModule l = cloud.limitVelocityOverLifetime;
                    l.enabled = true;
                    l.limit = 0.8f;
                    l.dampen = 0.06f;
                }
                Grow(cloud, 0.5f, 1.8f);
                Fade(cloud, 0.08f);

                ParticleSystem bits = Part("Shards", Vector3.zero, _shard, 1.6f, 0.05f, 4f, 80, 0, false);
                {
                    ParticleSystem.MainModule m = bits.main;
                    m.gravityModifier = 1f;
                    m.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 6f);
                    m.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.07f);
                    m.startRotation3D = true;
                    m.startRotationX = m.startRotationY = m.startRotationZ = new ParticleSystem.MinMaxCurve(-3f, 3f);
                    ParticleSystem.ShapeModule s = bits.shape;
                    s.shapeType = ParticleSystemShapeType.Sphere;
                    s.radius = 0.1f;
                    var look = bits.GetComponent<ParticleSystemRenderer>();
                    look.renderMode = ParticleSystemRenderMode.Mesh;
                    GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    look.mesh = cube.GetComponent<MeshFilter>().sharedMesh;
                    Object.DestroyImmediate(cube);
                }
            }

            void MakeGlowAndSound()
            {
                var lamp = new GameObject("Glow");
                lamp.transform.SetParent(_root.transform, false);
                lamp.transform.localPosition = new Vector3(0f, 1f, 0f);
                Light light = lamp.AddComponent<Light>();
                light.type = LightType.Point;
                light.range = 9f;
                light.color = new Color(1f, 0.52f, 0.18f);
                light.shadows = LightShadows.None;
                light.enabled = false;
                AudioSource sound = _root.AddComponent<AudioSource>();
                sound.playOnAwake = false;
                sound.loop = true;
                sound.spatialBlend = 1f;
                sound.minDistance = 4f;
                sound.maxDistance = 90f;
                sound.outputAudioMixerGroup = AudioAssets.Group("SFX");
                sound.volume = 0.8f;
                _prefab = PrefabUtility.SaveAsPrefabAsset(_root, _gen + "/Vehicles/PF_FX_VehicleDamage.prefab");
                Object.DestroyImmediate(_root);
            }

            ParticleSystem Part(
                string name,
                Vector3 at,
                Material material,
                float life,
                float size,
                float speed,
                int most,
                int across,
                bool plays
            )
            {
                var go = new GameObject(name);
                go.transform.SetParent(_root.transform, false);
                go.transform.localPosition = at;
                go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                var p = go.AddComponent<ParticleSystem>();
                p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ParticleSystem.MainModule main = p.main;
                main.startLifetime = life;
                main.startSize = size;
                main.startSpeed = speed;
                main.maxParticles = most;
                main.playOnAwake = false;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.scalingMode = ParticleSystemScalingMode.Local;
                main.startRotation = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
                ParticleSystem.EmissionModule emission = p.emission;
                emission.rateOverTime = 0f;
                var look = go.GetComponent<ParticleSystemRenderer>();
                look.sharedMaterial = material;
                look.shadowCastingMode = ShadowCastingMode.Off;
                look.receiveShadows = false;
                look.sortMode = ParticleSystemSortMode.OldestInFront;
                if (across > 0)
                {
                    ParticleSystem.TextureSheetAnimationModule sheet = p.textureSheetAnimation;
                    sheet.enabled = true;
                    sheet.numTilesX = sheet.numTilesY = across;
                    if (!plays)
                    {
                        sheet.frameOverTime = 0f;
                        sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.999f);
                    }
                    else
                    {
                        sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));
                    }
                }
                return p;
            }

            static void Grow(ParticleSystem p, float from, float to)
            {
                ParticleSystem.SizeOverLifetimeModule s = p.sizeOverLifetime;
                s.enabled = true;
                s.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, from, 1f, to));
            }

            static void Fade(ParticleSystem p, float full, float peak = 1f)
            {
                ParticleSystem.ColorOverLifetimeModule c = p.colorOverLifetime;
                c.enabled = true;
                var g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(peak, full), new GradientAlphaKey(0f, 1f) }
                );
                c.color = g;
            }
        }
    }
}
