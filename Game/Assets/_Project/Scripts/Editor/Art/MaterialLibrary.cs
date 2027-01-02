using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.Art
{
    /// <summary>Creates the URP materials the world importer uses, from the textures under Art/. Output goes to Generated/Materials.</summary>
    public static class MaterialLibrary
    {
        public const string PolyHaven = "Assets/_Project/Art/ThirdParty/PolyHaven/";

        /// <summary>Surfaces the project draws itself (Tools/assets).</summary>
        public const string Own = "Assets/_Project/Art/Environment/";
        public const string AmbientCG = "Assets/_Project/Art/ThirdParty/AmbientCG/";
        static string _out;

        public static void Begin(string generatedRoot)
        {
            _out = generatedRoot + "/Materials";
            if (!AssetDatabase.IsValidFolder(_out))
            {
                AssetDatabase.CreateFolder(generatedRoot, "Materials");
            }
        }

        public static T Load<T>(string path)
            where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                throw new System.IO.FileNotFoundException("Missing asset: " + path);
            }

            return asset;
        }

        public static Material Save(Material m, string name)
        {
            // The squares of the world share their materials: the first to ask makes one, the rest get the same.
            string path = _out + "/" + name + ".mat";
            var made = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (made)
            {
                Object.DestroyImmediate(m);
                return made;
            }
            m.enableInstancing = true;
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        /// <summary>
        /// Makes a material shine by itself, black too if it is to be turned up later. Unity 6.7 goes by the flag: with the one of before (indirect light only)
        /// it took the keyword out again as soon as the file was read, and no lamp in the world glowed (P-0118).
        /// </summary>
        public static void Shines(Material m, Color colour)
        {
            m.SetColor("_EmissionColor", colour);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
        }

        // GPU instancing on every material: the terrain draws its 180,000 trees in batches only when their materials allow it.
        static Material NewLit() => new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true };

        /// <summary>Photo-scanned surface: albedo, normal and mask (metallic R, occlusion G, smoothness A). metresPerTile is applied through UVs in
        /// metres.</summary>
        /// <param name="seen">What it looks like on the whole in daylight (<see cref="Surfaces"/>);
        /// the photograph only says how it varies (P-0083).</param>
        public static Material Pbr(
            string name,
            string set,
            float metresPerTile,
            Color seen,
            float normalScale = 1f,
            string from = PolyHaven
        )
        {
            var m = NewLit();
            string b = from + set + "/T_" + set;
            var mask = Load<Texture2D>(b + "_Mask.png");
            m.SetTexture("_BaseMap", Load<Texture2D>(b + "_Albedo.jpg"));
            m.SetColor("_BaseColor", PictureColour.TintFor(m.GetTexture("_BaseMap"), seen));
            m.SetTexture("_BumpMap", Load<Texture2D>(b + "_Normal.jpg"));
            m.SetFloat("_BumpScale", normalScale);
            m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_MetallicGlossMap", mask);
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.SetFloat("_Smoothness", 1f);
            m.SetTexture("_OcclusionMap", mask);
            m.EnableKeyword("_OCCLUSIONMAP");
            m.SetTextureScale("_BaseMap", Vector2.one / metresPerTile);
            return Save(m, name);
        }

        /// <summary>The one picture of dirt: clouds, streaks, specks (Tools/assets/make_grime.py).</summary>
        public static Texture2D Grime => Load<Texture2D>(Own + "Grime/T_Grime_Mask.png");

        /// <summary>The same surface after years in the rain (shader OpenWorld/Weathered); only for shapes of <see cref="MeshBuilder"/>, which say how
        /// high each point lies.</summary>
        public static Material Weathered(string name, string set, float metresPerTile, Color seen, Wear wear, float normalScale = 1f)
        {
            string b = PolyHaven + set + "/T_" + set;
            var m = new Material(Load<Shader>("Packages/com.tonysebastian.openworld/Shaders/Weathered.shader")) { enableInstancing = true };
            m.SetTexture("_BaseMap", Load<Texture2D>(b + "_Albedo.jpg"));
            m.SetTextureScale("_BaseMap", Vector2.one / metresPerTile);
            m.SetColor("_BaseColor", PictureColour.TintFor(m.GetTexture("_BaseMap"), seen));
            m.SetTexture("_BumpMap", Load<Texture2D>(b + "_Normal.jpg"));
            m.SetFloat("_BumpScale", normalScale);
            m.SetTexture("_MetallicGlossMap", Load<Texture2D>(b + "_Mask.png"));
            m.SetTexture("_Grime", Grime);
            m.SetFloat("_Mud", wear.Mud);
            m.SetFloat("_Damp", wear.Damp);
            m.SetFloat("_Streaks", wear.Streaks);
            m.SetFloat("_Pale", wear.Pale);
            m.SetColor("_StreakColour", wear.StreakColour);
            m.SetFloat("_Mean", wear.Mean);
            return Save(m, name);
        }

        /// <summary>
        /// The same for a shape from Blender, which says nothing of heights: all is laid on by where a point lies on it, its feet at nought
        /// (shader OpenWorld/Stands).
        /// </summary>
        /// <param name="paint">True: a painted wall, its colour even, the photograph only its plaster. False: the photograph itself.</param>
        /// <param name="top">From how high the rain runs down it, in metres; nothing runs down under a roof.</param>
        public static Material InTheRain(string name, string set, float metresPerTile, Color seen, bool paint, float top = 99f)
        {
            string b = PolyHaven + set + "/T_" + set;
            var photo = Load<Texture2D>(b + "_Albedo.jpg");
            var m = new Material(Load<Shader>("Packages/com.tonysebastian.openworld/Shaders/Stands.shader")) { enableInstancing = true };
            m.SetTexture(paint ? "_Plaster" : "_BaseMap", photo);
            m.SetColor("_BaseColor", paint ? seen : PictureColour.TintFor(photo, seen));
            m.SetTexture("_MetallicGlossMap", Load<Texture2D>(b + "_Mask.png"));
            m.SetTexture("_BumpMap", Load<Texture2D>(b + "_Normal.jpg"));
            m.SetTexture("_Grime", Grime);
            m.SetFloat("_ByPlace", 1f);
            m.SetFloat("_Metres", metresPerTile);
            m.SetFloat("_Top", top);
            return Save(m, name);
        }

        /// <summary>A road, which gets wet and gathers puddles in the rain (shader OpenWorld/Road).</summary>
        public static Material Road(string name, string set, float metresPerTile, Color seen, WetRoad wet, string from = PolyHaven)
        {
            string b = from + set + "/T_" + set;
            var m = new Material(Load<Shader>("Packages/com.tonysebastian.openworld/Shaders/Road.shader")) { enableInstancing = true };
            m.SetTexture("_BaseMap", Load<Texture2D>(b + "_Albedo.jpg"));
            m.SetTextureScale("_BaseMap", Vector2.one / metresPerTile);
            m.SetColor("_BaseColor", PictureColour.TintFor(m.GetTexture("_BaseMap"), seen));
            m.SetTexture("_BumpMap", Load<Texture2D>(b + "_Normal.jpg"));
            m.SetTexture("_MetallicGlossMap", Load<Texture2D>(b + "_Mask.png"));
            m.SetTexture("_Grime", Grime);
            m.SetFloat("_Drinks", wet.Drinks);
            m.SetFloat("_Puddles", wet.Puddles);
            m.SetColor("_Soup", wet.Water);
            m.SetFloat("_Clouded", wet.Clouded);
            return Save(m, name);
        }

        public static Material Plain(string name, Color color, float smoothness, float metallic = 0f, Color? emission = null)
        {
            var m = NewLit();
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            if (emission.HasValue)
            {
                Shines(m, emission.Value);
            }
            return Save(m, name);
        }

        /// <summary>For shapes that are never seen and only cast a shadow: thin sheets cast it from both sides.</summary>
        public static Material ShadowOnly()
        {
            Material m = NewLit();
            m.SetFloat("_Cull", (float)CullMode.Off);
            return Save(m, "M_Shadow_Only");
        }

        public static Material Glass(string name, Color tint)
        {
            var m = NewLit();
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", 0.96f);
            m.SetFloat("_Surface", 1f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            return Save(m, name);
        }

        /// <summary>A person's skin, cloth, hair or eyes from a texture (and normal map if there is one). Cut-out is for hair cards, brows and
        /// lashes.</summary>
        public static Material Character(
            string name,
            Texture2D albedo,
            Texture2D normal,
            float smoothness,
            bool cutout,
            bool highlights = true
        )
        {
            var m = NewLit();
            m.SetTexture("_BaseMap", albedo);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", smoothness);
            if (normal)
            {
                m.SetTexture("_BumpMap", normal);
                m.EnableKeyword("_NORMALMAP");
            }
            // Black hair on flat cards catches the sun as one grey sheet; real hair scatters it. No direct highlight on such parts.
            if (!highlights)
            {
                m.SetFloat("_SpecularHighlights", 0f);
                m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            }
            if (cutout)
            {
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.3f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.SetFloat("_Cull", (float)CullMode.Off);
                m.SetOverrideTag("RenderType", "TransparentCutout");
                m.renderQueue = (int)RenderQueue.AlphaTest;
            }
            return Save(m, name);
        }

        /// <summary>Skin (OpenWorld/Skin): light goes in and comes out again, red the furthest.</summary>
        public static Material Skin(string name, Texture2D albedo, Texture2D normal, float smoothness)
        {
            var m = new Material(Load<Shader>("Packages/com.tonysebastian.openworld/Shaders/Skin.shader"));
            m.SetTexture("_BaseMap", albedo);
            m.SetFloat("_Smoothness", smoothness);
            if (normal)
            {
                m.SetTexture("_BumpMap", normal);
            }

            return Save(m, name);
        }

        /// <summary>Leaves on cards (OpenWorld/Foliage): alpha-tested, two-sided, light comes through, moved by the wind. Far pictures of trees stand
        /// still.</summary>
        public static Material Foliage(string name, Texture2D albedo, Color tint, float wind = 1f)
        {
            var m = new Material(Load<Shader>("Packages/com.tonysebastian.openworld/Shaders/Foliage.shader")) { enableInstancing = true };
            m.SetTexture("_BaseMap", albedo);
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Cutoff", 0.35f);
            m.SetFloat("_Wind", wind);
            m.SetFloat("_Through", 0.55f * wind);
            return Save(m, name);
        }

        /// <summary>A trunk or a stem (OpenWorld/Bark): many go in one draw, which URP's own lit shader does not do for trees.</summary>
        public static Material Bark(string name, string set, Color tint)
        {
            var m = new Material(Load<Shader>("Packages/com.tonysebastian.openworld/Shaders/Bark.shader"));
            m.SetColor("_BaseColor", tint);
            if (set == null)
            {
                return Save(m, name);
            }

            string b = PolyHaven + set + "/T_" + set;
            m.SetTexture("_BaseMap", Load<Texture2D>(b + "_Albedo.jpg"));
            m.SetTexture("_BumpMap", Load<Texture2D>(b + "_Normal.jpg"));
            return Save(m, name);
        }

        /// <summary>A picture with holes in it: what is clear in the picture is not there.</summary>
        public static Material CutOut(string name, Texture2D picture, float smoothness)
        {
            Material m = Plain(name, picture, smoothness);
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.5f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetOverrideTag("RenderType", "TransparentCutout");
            m.renderQueue = (int)RenderQueue.AlphaTest;
            UnityEditor.EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>One picture on a flat thing. Road signs have a reflective face: some of its own light keeps it readable against the sky.</summary>
        public static Material Plain(string name, Texture2D picture, float smoothness, float glow = 0f)
        {
            var m = NewLit();
            m.SetTexture("_BaseMap", picture);
            m.SetFloat("_Smoothness", smoothness);
            if (glow > 0f)
            {
                m.SetTexture("_EmissionMap", picture);
                Shines(m, Color.white * glow);
            }
            return Save(m, name);
        }
    }
}
