using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.Build
{
    /// <summary>The pictures of a phone's game, Android and iPhone alike. Run by the build machine alone; the other platforms' stay as they are.</summary>
    public static class PhoneTextures
    {
        private static readonly string[] searchInFolders = new[] { "Assets/_Project/Art", "Assets/_Project/UI" };

        /// <summary>Whether the game being made is for a phone.</summary>
        public static bool ForAPhone =>
            EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android
            || EditorUserBuildSettings.activeBuildTarget == BuildTarget.iOS;

        /// <summary>
        /// Every texture in ASTC: fine blocks where the eye looks closely or an edge is cut out (faces, clothes, leaves, writing, relief), coarser ones on
        /// ground, walls and bark. Run before the world is made, so that
        /// nothing is brought in twice.
        /// </summary>
        public static void Set()
        {
            string platform = EditorUserBuildSettings.activeBuildTarget == BuildTarget.iOS ? "iPhone" : "Android";
            int changed = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", searchInFolders))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                    {
                        continue;
                    }

                    TextureImporterPlatformSettings phone = importer.GetPlatformTextureSettings(platform);
                    (int most, TextureImporterFormat format) = For(path, importer);
                    if (phone.overridden && phone.maxTextureSize == most && phone.format == format)
                    {
                        continue;
                    }

                    phone.overridden = true;
                    phone.maxTextureSize = most;
                    phone.format = format;
                    phone.compressionQuality = 50;
                    importer.SetPlatformTextureSettings(phone);
                    importer.SaveAndReimport();
                    changed++;
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            Debug.Log($"IDUKKI_PHONE {changed} textures set for phones");
        }

        static (int most, TextureImporterFormat format) For(string path, TextureImporter importer)
        {
            int own = importer.maxTextureSize;
            if (importer.textureShape == TextureImporterShape.Texture2DArray)
            {
                return (own, TextureImporterFormat.ASTC_5x5); // a sheet of many pictures: its size is that of all together
            }

            if (path.Contains("/Signs/") || path.Contains("/UI/"))
            {
                return (Mathf.Min(own, 4096), TextureImporterFormat.ASTC_4x4);
            }

            if (path.Contains("/Characters/") || path.Contains("/Vegetation/"))
            {
                return (Mathf.Min(own, 2048), TextureImporterFormat.ASTC_4x4);
            }

            if (importer.textureType == TextureImporterType.NormalMap)
            {
                return (Mathf.Min(own, 1024), TextureImporterFormat.ASTC_5x5);
            }

            return (Mathf.Min(own, 1024), TextureImporterFormat.ASTC_6x6);
        }
    }
}
