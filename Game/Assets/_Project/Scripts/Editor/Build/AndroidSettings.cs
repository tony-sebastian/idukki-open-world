using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.Build
{
    /// <summary>
    /// What a phone needs that a computer does not (docs/briefs/four-platforms.md): 64-bit code, Vulkan with OpenGL ES behind it, textures in ASTC at sizes a
    /// phone can show, and a screen that lies on its side.
    /// Applied by the Android build alone, on the build machine; the project's own settings and the other platforms' textures stay as they are.
    /// </summary>
    public static class AndroidSettings
    {
        const string Package = "com.tonysebastian.kunnimanikkavu";
        private static readonly string[] searchInFolders = new[] { "Assets/_Project/Art", "Assets/_Project/UI" };

        public static void Apply()
        {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, Package);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.Android.useCustomKeystore = false; // signed with a debug key until he has an account for a shop
            PlayerSettings.Android.optimizedFramePacing = true; // each picture as long on the screen as the next (P-0082)
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            EditorUserBuildSettings.buildAppBundle = false;
            DirectionsAsTheyAre();
            Debug.Log("IDUKKI_ANDROID settings applied: " + Package);
        }

        // Unity packs directions and picture coordinates of a build's shapes to half their size. Not on a phone (P-0068).
        static void DirectionsAsTheyAre()
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            settings.FindProperty("VertexChannelCompressionMask").intValue = 0;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Every texture in ASTC: fine blocks where the eye looks closely or an edge is cut out (faces, clothes, leaves, writing, relief), coarser ones on
        /// ground, walls and bark. Run before the world is made, so that
        /// nothing is brought in twice.
        /// </summary>
        public static void Textures()
        {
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

                    TextureImporterPlatformSettings phone = importer.GetPlatformTextureSettings("Android");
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

            Debug.Log($"IDUKKI_ANDROID {changed} textures set for phones");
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
