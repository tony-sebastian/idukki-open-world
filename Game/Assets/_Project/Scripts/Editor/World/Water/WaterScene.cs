using Idukki.Editor.Art;
using OpenWorld.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>What the camera needs to see under water, and the spray and foam.</summary>
    public static class WaterScene
    {
        /// <summary>What the camera needs to see under water, and the spray and foam.</summary>
        public static void SetUp(GameObject camera)
        {
            camera
                .AddComponent<OpenWorld.Rendering.UnderwaterView>()
                .Configure(
                    MaterialLibrary.Save(new Material(Shader.Find("OpenWorld/Underwater")), "M_Underwater"),
                    MaterialLibrary.Load<Texture2D>("Assets/_Project/Art/Environment/T_Water_Patterns.png")
                );
            camera.AddComponent<OpenWorld.Rendering.WaterMirror>();
            var root = new GameObject("Water Effects");
            root.AddComponent<OpenWorld.Rendering.WaterRings>()
                .Configure(MaterialLibrary.Load<Shader>("Packages/com.tonysebastian.openworld/Shaders/Rings.shader"));
            Material drop = Rivers.Sprite("M_FX_Spray", "T_FX_Spray");
            Material foam = Rivers.Sprite("M_FX_Foam", "T_FX_Foam");
            Material bubble = Rivers.Sprite("M_FX_Bubble", "T_FX_Bubble");
            root.AddComponent<WaterEffects>()
                .Configure(
                    Part("Spray", drop, 600, 1f, false, root),
                    Part("Foam", foam, 260, 0f, true, root),
                    Part("Bubbles", bubble, 200, -0.02f, false, root)
                );
        }

        static ParticleSystem Part(string name, Material look, int most, float falls, bool lies, GameObject root)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            var p = go.AddComponent<ParticleSystem>();
            p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule m = p.main;
            m.playOnAwake = true;
            m.loop = true;
            m.maxParticles = most;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.gravityModifier = falls;
            m.startSpeed = 0f;
            m.startRotation3D = lies;
            ParticleSystem.EmissionModule e = p.emission;
            e.rateOverTime = 0f;
            ParticleSystem.ShapeModule s = p.shape;
            s.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = look;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (lies)
            {
                r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            }
            ParticleSystem.ColorOverLifetimeModule c = p.colorOverLifetime;
            c.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(lies ? 0f : 0.9f, 0f),
                    new GradientAlphaKey(lies ? 0.75f : 0.8f, 0.15f),
                    new GradientAlphaKey(0f, 1f),
                }
            );
            c.color = g;
            if (lies)
            {
                ParticleSystem.SizeOverLifetimeModule z = p.sizeOverLifetime;
                z.enabled = true;
                z.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.5f, 1f, 1.9f));
            }
            return p;
        }
    }
}
