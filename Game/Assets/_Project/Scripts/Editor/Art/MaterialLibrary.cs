using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.Art
{
    /// <summary>Creates the URP materials the world importer uses, from the textures under Art/. Output goes to Generated/Materials.</summary>
    public static class MaterialLibrary
    {
        public const string PolyHaven = "Assets/_Project/Art/ThirdParty/PolyHaven/";
        static string _out;

        public static void Begin(string generatedRoot) { _out = generatedRoot + "/Materials"; AssetDatabase.CreateFolder(generatedRoot, "Materials"); }

        public static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new System.IO.FileNotFoundException("Missing asset: " + path);
            return asset;
        }

        static Material Save(Material m, string name) 
        {
            // The squares of the world share their materials: the first to ask makes one, the rest get the same.
            string path = _out + "/" + name + ".mat"; var made = AssetDatabase.LoadAssetAtPath<Material>(path); if (made) { Object.DestroyImmediate(m); return made; }
            m.enableInstancing = true; AssetDatabase.CreateAsset(m, path); return m;
        }
        // GPU instancing on every material: the terrain draws its 180,000 trees in batches only when their materials allow it.
        static Material NewLit() => new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true };

        /// <summary>Photo-scanned surface: albedo, normal and mask (metallic R, occlusion G, smoothness A). metresPerTile is applied through UVs in metres.</summary>
        public static Material Pbr(string name, string set, float metresPerTile, Color tint, float normalScale = 1f)
        {
            var m = NewLit(); string b = PolyHaven + set + "/T_" + set; var mask = Load<Texture2D>(b + "_Mask.png");
            m.SetTexture("_BaseMap", Load<Texture2D>(b + "_Albedo.jpg")); m.SetColor("_BaseColor", tint);
            m.SetTexture("_BumpMap", Load<Texture2D>(b + "_Normal.jpg")); m.SetFloat("_BumpScale", normalScale); m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_MetallicGlossMap", mask); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", 1f);
            m.SetTexture("_OcclusionMap", mask); m.EnableKeyword("_OCCLUSIONMAP");
            m.SetTextureScale("_BaseMap", Vector2.one / metresPerTile);
            return Save(m, name);
        }

        public static Material Plain(string name, Color color, float smoothness, float metallic = 0f, Color? emission = null)
        {
            var m = NewLit(); m.SetColor("_BaseColor", color); m.SetFloat("_Smoothness", smoothness); m.SetFloat("_Metallic", metallic);
            if (emission.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
            return Save(m, name);
        }

        public static Material Glass(string name, Color tint)
        {
            var m = NewLit(); m.SetColor("_BaseColor", tint); m.SetFloat("_Smoothness", 0.96f);
            m.SetFloat("_Surface", 1f); m.SetOverrideTag("RenderType", "Transparent"); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent;
            return Save(m, name);
        }

        /// <summary>A person's skin, cloth, hair or eyes from a texture (and normal map if there is one). Cut-out is for hair cards, brows and lashes.</summary>
        public static Material Character(string name, Texture2D albedo, Texture2D normal, float smoothness, bool cutout, bool highlights = true)
        {
            var m = NewLit(); m.SetTexture("_BaseMap", albedo); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", smoothness);
            if (normal) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }
            // Black hair on flat cards catches the sun as one grey sheet; real hair scatters it. No direct highlight on such parts.
            if (!highlights) { m.SetFloat("_SpecularHighlights", 0f); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); }
            if (cutout)
            {
                m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.3f); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cull", (float)CullMode.Off);
                m.SetOverrideTag("RenderType", "TransparentCutout"); m.renderQueue = (int)RenderQueue.AlphaTest;
            }
            return Save(m, name);
        }

        /// <summary>Alpha-tested, two-sided card material for leaves and billboards.</summary>
        public static Material Foliage(string name, Texture2D albedo, Color tint)
        {
            var m = NewLit(); m.SetTexture("_BaseMap", albedo); m.SetColor("_BaseColor", tint); m.SetFloat("_Smoothness", 0f);
            m.SetFloat("_SpecularHighlights", 0f); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); m.SetFloat("_EnvironmentReflections", 0f); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");   // leaves must not mirror the sky
            m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.35f); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cull", (float)CullMode.Off);
            m.SetOverrideTag("RenderType", "TransparentCutout"); m.renderQueue = (int)RenderQueue.AlphaTest;
            return Save(m, name);
        }

        /// <summary>One picture on a flat thing. Road signs have a reflective face: some of its own light keeps it readable against the sky.</summary>
        public static Material Plain(string name, Texture2D picture, float smoothness, float glow = 0f)
        {
            var m = NewLit(); m.SetTexture("_BaseMap", picture); m.SetFloat("_Smoothness", smoothness);
            if (glow > 0f) { m.SetTexture("_EmissionMap", picture); m.SetColor("_EmissionColor", Color.white * glow); m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack; }
            return Save(m, name);
        }

        public static Material Water(string name, Texture2D normal, float metresPerTile)
        {
            var m = NewLit(); m.SetColor("_BaseColor", new Color(0.085f, 0.115f, 0.075f)); m.SetFloat("_Smoothness", 0.93f);       // shallow hill water: green-brown, and mostly a mirror of sky and trees
            m.SetTexture("_BumpMap", normal); m.SetFloat("_BumpScale", 0.10f); m.EnableKeyword("_NORMALMAP"); m.SetTextureScale("_BaseMap", Vector2.one / metresPerTile);
            // the same ripples again at a much finer scale, so the surface never shows one repeating tile
            m.SetTexture("_DetailNormalMap", normal); m.SetFloat("_DetailNormalMapScale", 0.22f); m.SetTextureScale("_DetailAlbedoMap", Vector2.one * 3.7f); m.EnableKeyword("_DETAIL_MULX2");
            return Save(m, name);
        }
    }
}
