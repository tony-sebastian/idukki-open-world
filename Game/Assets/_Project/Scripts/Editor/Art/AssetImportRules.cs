using System.IO;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.Art
{
    /// <summary>Import settings by naming convention (docs/standards/ART.md): _Normal, _Mask, HDR_, HDRCube_, foliage alpha, models.</summary>
    public sealed class AssetImportRules : AssetPostprocessor
    {
        const string Root = "Assets/_Project/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root)) return;
            Apply((TextureImporter)assetImporter, assetPath);
        }

        static bool Apply(TextureImporter ti, string path)
        {
            string n = Path.GetFileNameWithoutExtension(path); bool changed = false;
            if (n.EndsWith("_Normal") && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; changed = true; }
            if (n.EndsWith("_Mask") && ti.sRGBTexture) { ti.sRGBTexture = false; changed = true; }
            if (n.StartsWith("HDRCube_") && ti.textureShape != TextureImporterShape.TextureCube)
            {
                ti.textureShape = TextureImporterShape.TextureCube; ti.maxTextureSize = 512;
                var s = new TextureImporterSettings(); ti.ReadTextureSettings(s);
                s.generateCubemap = TextureImporterGenerateCubemap.Cylindrical; s.cubemapConvolution = TextureImporterCubemapConvolution.Specular; ti.SetTextureSettings(s); changed = true;
            }
            if (n.StartsWith("HDR_") && ti.maxTextureSize != 4096) { ti.maxTextureSize = 4096; ti.wrapModeU = TextureWrapMode.Repeat; ti.wrapModeV = TextureWrapMode.Clamp; changed = true; }
            bool foliage = (path.Contains("/Vegetation/") && n.EndsWith("_Albedo")) || n.EndsWith("_Billboard");
            if (foliage && !ti.mipMapsPreserveCoverage)
            {
                ti.alphaIsTransparency = true; ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = 0.35f; ti.wrapMode = TextureWrapMode.Clamp; changed = true;
            }
            return changed;
        }

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Root)) return;
            var mi = (ModelImporter)assetImporter; mi.importCameras = false; mi.importLights = false; mi.importBlendShapes = false;
            mi.animationType = ModelImporterAnimationType.None; mi.importNormals = ModelImporterNormals.Import;
        }

        /// <summary>Re-imports any texture whose settings do not match the rules (covers assets imported before this class compiled).</summary>
        public static void EnsureAll()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture", new[] { "Assets/_Project" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is TextureImporter ti && Apply(ti, path)) ti.SaveAndReimport();
            }
        }
    }
}
