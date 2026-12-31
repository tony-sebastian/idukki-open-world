using Idukki.Editor.Art;
using Idukki.Editor.Audio;
using Idukki.Vehicles;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using StringComparison = System.StringComparison;

namespace Idukki.Editor.World
{
    /// <summary>The smoke, flames, explosion and flying bits of a damaged vehicle, as one prefab that <see cref="VehicleDamage"/> puts on a vehicle when it is
    /// first needed.</summary>
    public static class VehicleEffects
    {
        const string Dir = "Assets/_Project/Art/Effects/";
        static GameObject _prefab;
        static Material _burnt;
        static string _for;

        /// <summary>Gives a vehicle its damage: which part dents, and where its engine is (+1 front, -1 back).</summary>
        public static void AddDamage(GameObject vehicle, MeshFilter bodywork, float engineAt, string gen)
        {
            if (!_prefab || _for != gen)
            {
                Build(gen);
            }
            // Lamps: every part made of lamp glass, wherever it is on the vehicle; the beam starts in the middle of the front ones.
            var glass = new System.Collections.Generic.List<Headlamps.Glass>();
            Vector3 at = Vector3.zero;
            int parts = 0;
            foreach (MeshRenderer r in vehicle.GetComponentsInChildren<MeshRenderer>(true))
            {
                for (int k = 0; k < r.sharedMaterials.Length; k++)
                {
                    Material m = r.sharedMaterials[k];
                    if (
                        !m
                        || !(
                            m.name.EndsWith("_Headlight", StringComparison.Ordinal)
                            || m.name.EndsWith("_TailLight", StringComparison.Ordinal)
                        )
                        || r.name is "Needle"
                        || r.GetComponentInParent<Dial>()
                    )
                    {
                        continue;
                    }

                    bool tail = m.name.EndsWith("_TailLight", StringComparison.Ordinal);
                    glass.Add(
                        new Headlamps.Glass
                        {
                            Of = r,
                            Part = k,
                            Tail = tail,
                        }
                    );
                    if (tail)
                    {
                        continue;
                    }

                    Mesh mesh = r.GetComponent<MeshFilter>().sharedMesh;
                    at += vehicle.transform.InverseTransformPoint(r.transform.TransformPoint(mesh.GetSubMesh(k).bounds.center));
                    parts++;
                }
            }

            vehicle
                .AddComponent<Headlamps>()
                .Configure(
                    glass.ToArray(),
                    (parts > 0 ? at / parts : new Vector3(0f, 0.4f, 1.5f)) + Vector3.forward * 0.12f,
                    vehicle.name.Contains("Auto") ? 0.55f : 1f
                );
            vehicle.AddComponent<WheelSpray>().Configure(_mud, _dust);
            vehicle.AddComponent<VehicleDamage>().Configure(bodywork, engineAt, _prefab, _burnt);
            // What earth clings to: the painted panels, the hood and the wheels.
            var dirty = new System.Collections.Generic.List<Renderer>();
            foreach (MeshRenderer r in vehicle.GetComponentsInChildren<MeshRenderer>(true))
            {
                bool any = false;
                foreach (Material m in r.sharedMaterials)
                {
                    any |= Coach(m);
                }

                if (any)
                {
                    dirty.Add(r);
                }
            }
            vehicle.AddComponent<VehicleDirt>().Configure(dirty.ToArray());
        }

        /// <summary>Gives a vehicle's plain paint the shader that shows dirt, keeping its colour and shine. False if earth does not cling to such a
        /// thing.</summary>
        public static bool Coach(Material m)
        {
            if (!m)
            {
                return false;
            }

            bool wheel = m.name.Contains("_Rubber") || m.name.Contains("_Rim");
            if (
                !wheel
                && !m.name.Contains("_Paint")
                && !m.name.Contains("_Yellow")
                && !m.name.Contains("_Canvas")
                && !m.name.Contains("_Trim_")
                && !m.name.Contains("_Stripe_")
            )
            {
                return false;
            }

            if (m.shader.name == "Idukki/Coachwork")
            {
                return true;
            }

            Color paint = m.GetColor("_BaseColor");
            float shine = m.GetFloat("_Smoothness");
            float metal = m.GetFloat("_Metallic");
            m.shader = Shader.Find("Idukki/Coachwork");
            m.SetColor("_BaseColor", paint);
            m.SetFloat("_Smoothness", shine);
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_DirtFrom", wheel ? 1.05f : 1.15f);
            m.SetFloat("_DirtSpan", wheel ? 1.7f : 0.95f);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return true;
        }

        /// <summary>A burst of blood drops, for the urumi (Combat/Gore).</summary>
        public static GameObject Blood(string gen)
        {
            Material drop = Sprite("M_FX_BloodDrop", "T_FX_BloodDrop", false, true);
            AssetDatabase.CreateAsset(drop, gen + "/Characters/M_FX_BloodDrop.mat");
            var go = new GameObject("PF_FX_Blood");
            var p = go.AddComponent<ParticleSystem>();
            p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule m = p.main;
            m.playOnAwake = false;
            m.loop = true;
            m.duration = 5f;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.9f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 4.6f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.05f);
            m.gravityModifier = 1f;
            m.maxParticles = 90;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule e = p.emission;
            e.rateOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 70f, 1f, 0f));
            ParticleSystem.ShapeModule s = p.shape;
            s.shapeType = ParticleSystemShapeType.Cone;
            s.angle = 21f;
            s.radius = 0.03f;
            var look = go.GetComponent<ParticleSystemRenderer>();
            look.sharedMaterial = drop;
            look.renderMode = ParticleSystemRenderMode.Stretch;
            look.velocityScale = 0.035f;
            look.lengthScale = 1.1f;
            look.shadowCastingMode = ShadowCastingMode.Off;
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, gen + "/Characters/PF_FX_Blood.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        /// <summary>The light a fast blade leaves behind it (Combat/BladeLook): seen from both sides, brightness in the mesh's own colours.</summary>
        public static Material Sheen()
        {
            Material m = Sprite("M_Urumi_Sheen", "T_FX_Spray", true);
            m.SetTexture("_BaseMap", null);
            m.SetFloat("_Cull", 0f);
            return m;
        }

        static Material Sprite(string name, string texture, bool glows, bool lit = false)
        {
            var m = new Material(
                Shader.Find(lit ? "Universal Render Pipeline/Particles/Simple Lit" : "Universal Render Pipeline/Particles/Unlit")
            )
            {
                name = name,
            };
            m.SetTexture("_BaseMap", MaterialLibrary.Load<Texture2D>(Dir + texture + ".png"));
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", glows ? 2f : 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(glows ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent + (glows ? 1 : 0);
            return m;
        }

        static ParticleSystem _mud;
        static ParticleSystem _dust;

        // One spray for clods, one for dust; Vehicles/WheelSpray says when and where.
        static ParticleSystem Spray(string gen, string name, Material look, int most, float falls, float grow, Color colour)
        {
            var go = new GameObject("PF_FX_" + name);
            var p = go.AddComponent<ParticleSystem>();
            p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule m = p.main;
            m.playOnAwake = true;
            m.loop = true;
            m.maxParticles = most;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.gravityModifier = falls;
            m.startSpeed = 0f;
            m.startColor = colour;
            ParticleSystem.EmissionModule e = p.emission;
            e.rateOverTime = 0f;
            ParticleSystem.ShapeModule s = p.shape;
            s.enabled = false;
            ParticleSystem.SizeOverLifetimeModule z = p.sizeOverLifetime;
            z.enabled = true;
            z.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f / grow, 1f, 1f));
            ParticleSystem.ColorOverLifetimeModule c = p.colorOverLifetime;
            c.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0.9f, 0f),
                    new GradientAlphaKey(falls > 0.5f ? 0.9f : 0.35f, 0.5f),
                    new GradientAlphaKey(0f, 1f),
                }
            );
            c.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = look;
            r.shadowCastingMode = ShadowCastingMode.Off;
            if (falls < 0.5f)
            {
                ParticleSystem.TextureSheetAnimationModule t = p.textureSheetAnimation;
                t.enabled = true;
                t.numTilesX = t.numTilesY = 4;
                t.frameOverTime = 0f;
                t.startFrame = new ParticleSystem.MinMaxCurve(0f, 1f);
            }
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, gen + "/Vehicles/PF_FX_" + name + ".prefab");
            Object.DestroyImmediate(go);
            return prefab.GetComponent<ParticleSystem>();
        }

        static void Build(string gen)
        {
            _for = gen;
            if (!AssetDatabase.IsValidFolder(gen + "/Vehicles"))
            {
                AssetDatabase.CreateFolder(gen, "Vehicles");
            }

            Material smoke = Sprite("M_FX_Smoke", "T_FX_Smoke", false, true);
            Material flame = Sprite("M_FX_Flame", "T_FX_Flame", true);
            Material blast = Sprite("M_FX_Blast", "T_FX_Blast", false);
            foreach (Material m in new[] { smoke, flame, blast })
            {
                AssetDatabase.CreateAsset(m, $"{gen}/Vehicles/{m.name}.mat");
            }

            _burnt = MaterialLibrary.Plain("M_Vehicle_Burnt", new Color(0.022f, 0.019f, 0.017f), 0.12f);
            Material shard = MaterialLibrary.Plain("M_FX_Shard", new Color(0.55f, 0.57f, 0.58f), 0.75f, 0.4f);

            Material clod = Sprite("M_FX_Mud", "T_FX_Spray", false, true);
            AssetDatabase.CreateAsset(clod, gen + "/Vehicles/M_FX_Mud.mat");
            _mud = Spray(gen, "Mud", clod, 260, 1f, 1f, new Color(0.17f, 0.095f, 0.055f, 1f));
            _dust = Spray(gen, "Dust", smoke, 120, -0.01f, 2.6f, new Color(0.62f, 0.40f, 0.26f, 0.42f));

            var root = new GameObject("PF_FX_VehicleDamage");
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
                go.transform.SetParent(root.transform, false);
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
            void Grow(ParticleSystem p, float from, float to)
            {
                ParticleSystem.SizeOverLifetimeModule s = p.sizeOverLifetime;
                s.enabled = true;
                s.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, from, 1f, to));
            }
            void Fade(ParticleSystem p, float full, float peak = 1f)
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

            ParticleSystem wisp = Part("Smoke", new Vector3(0f, 0.25f, 0f), smoke, 3.4f, 0.9f, 1.5f, 90, 4, false);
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
            ParticleSystem fire = Part("Flames", new Vector3(0f, 0.15f, 0f), flame, 0.95f, 1.5f, 0.7f, 40, 8, false);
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

            ParticleSystem ball = Part("Blast", Vector3.zero, blast, 1.7f, 7f, 1.6f, 14, 8, true);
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
            ParticleSystem cloud = Part("Cloud", Vector3.zero, smoke, 5.5f, 4f, 2.4f, 26, 4, false);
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

            ParticleSystem bits = Part("Shards", Vector3.zero, shard, 1.6f, 0.05f, 4f, 80, 0, false);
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

            var lamp = new GameObject("Glow");
            lamp.transform.SetParent(root.transform, false);
            lamp.transform.localPosition = new Vector3(0f, 1f, 0f);
            Light light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 9f;
            light.color = new Color(1f, 0.52f, 0.18f);
            light.shadows = LightShadows.None;
            light.enabled = false;
            AudioSource sound = root.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            sound.loop = true;
            sound.spatialBlend = 1f;
            sound.minDistance = 4f;
            sound.maxDistance = 90f;
            sound.outputAudioMixerGroup = AudioAssets.Group("SFX");
            sound.volume = 0.8f;
            _prefab = PrefabUtility.SaveAsPrefabAsset(root, gen + "/Vehicles/PF_FX_VehicleDamage.prefab");
            Object.DestroyImmediate(root);
        }
    }
}
