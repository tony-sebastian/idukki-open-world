using Idukki.Editor.Art;
using OpenWorld.Vehicles;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using StringComparison = System.StringComparison;

namespace Idukki.Editor.World
{
    /// <summary>The smoke, flames, explosion and flying bits of a damaged vehicle, as one prefab that <see cref="VehicleDamage"/> puts on a vehicle when it is
    /// first needed.</summary>
    public static partial class VehicleEffects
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
            FindTheLamps(vehicle, glass, ref at, ref parts);

            vehicle
                .AddComponent<Headlamps>()
                .Configure(
                    glass.ToArray(),
                    (parts > 0 ? at / parts : new Vector3(0f, 0.4f, 1.5f)) + Vector3.forward * 0.12f,
                    vehicle.name.Contains("Auto") ? 0.55f : 1f
                );
            vehicle.AddComponent<WheelSpray>().Configure(_mud, _dust);
            vehicle.AddComponent<Sparks>().Configure(_sparks);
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

        static void FindTheLamps(GameObject vehicle, System.Collections.Generic.List<Headlamps.Glass> glass, ref Vector3 at, ref int parts)
        {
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
                            || m.name.EndsWith("_Reverse", StringComparison.Ordinal)
                        )
                        || r.name is "Needle"
                        || r.GetComponentInParent<Dial>()
                    )
                    {
                        continue;
                    }

                    bool tail = m.name.EndsWith("_TailLight", StringComparison.Ordinal);
                    bool reverse = m.name.EndsWith("_Reverse", StringComparison.Ordinal);
                    glass.Add(
                        new Headlamps.Glass
                        {
                            Of = r,
                            Part = k,
                            Tail = tail,
                            Reverse = reverse,
                        }
                    );
                    if (tail || reverse)
                    {
                        continue;
                    }

                    Mesh mesh = r.GetComponent<MeshFilter>().sharedMesh;
                    at += vehicle.transform.InverseTransformPoint(r.transform.TransformPoint(mesh.GetSubMesh(k).bounds.center));
                    parts++;
                }
            }
        }

        static readonly string[] s_painted = { "_Paint", "_Yellow", "_Canvas", "_Trim_", "_Stripe_", "_Livery_" };

        /// <summary>Gives a vehicle's plain paint the shader that shows dirt, keeping its colour and shine. False if earth does not cling to such a
        /// thing.</summary>
        public static bool Coach(Material m)
        {
            if (!m)
            {
                return false;
            }

            bool seat = m.name.EndsWith("_Seat", StringComparison.Ordinal);
            bool wheel = m.name.Contains("_Rubber") || m.name.Contains("_Rim");
            if (!wheel && !seat && !System.Array.Exists(s_painted, m.name.Contains))
            {
                return false;
            }

            if (m.shader.name == "OpenWorld/Coachwork")
            {
                return true;
            }

            Color paint = m.GetColor("_BaseColor");
            float shine = m.GetFloat("_Smoothness");
            float metal = m.GetFloat("_Metallic");
            Texture picture = m.GetTexture("_BaseMap");
            m.shader = Shader.Find("OpenWorld/Coachwork");
            m.SetColor("_BaseColor", paint);
            m.SetFloat("_Smoothness", shine);
            m.SetFloat("_Metallic", metal);
            if (picture)
            {
                m.SetTexture("_BaseMap", picture);
                m.SetFloat("_Picture", 1f);
                m.EnableKeyword("_PICTURE");
            }

            m.SetFloat(
                "_DirtFrom",
                wheel ? 1.05f
                    : seat ? 0.2f
                    : m.name.Contains("_PaintDoor") ? 0.62f // measured from its own foot, half a metre above the road
                    : 1.15f
            );
            m.SetFloat("_DirtSpan", wheel ? 1.7f : 0.95f);
            m.SetFloat("_DirtHigh", m.name.StartsWith("M_Bus", StringComparison.Ordinal) && !wheel ? 0.15f : 1f); // a bus is washed at the depot, and is high
            if (m.name.StartsWith("M_Moto", StringComparison.Ordinal))
            {
                // Wiped with a cloth every morning: a breath of dust all over. Nothing "low down": its wheels and fork are parts of their own and measure
                // the height from their own middle, so that they stood there in mud to the top.
                m.SetFloat("_DirtFrom", -10f);
                m.SetFloat("_DirtHigh", 0.1f);
            }

            if (seat || m.name.Contains("_Canvas"))
            {
                m.SetTexture("_Creases", WornCloth.Picture);
                m.SetFloat("_Cloth", seat ? 0.22f : 0.26f);
            }
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return true;
        }

        /// <summary>A burst of blood drops, for the urumi (People/Gore).</summary>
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
        static ParticleSystem _sparks;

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

        static void Build(string gen) => new DamageEffects(gen).Run();
    }
}
