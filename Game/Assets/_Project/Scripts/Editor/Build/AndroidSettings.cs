using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.Build
{
    /// <summary>
    /// What a phone needs that a computer does not (docs/briefs/four-platforms.md): 64-bit code, Vulkan with OpenGL ES behind it, textures in ASTC at sizes a
    /// phone can show (PhoneTextures), and a screen that lies on its side.
    /// Applied by the Android build alone, on the build machine; the project's own settings and the other platforms' textures stay as they are.
    /// </summary>
    public static class AndroidSettings
    {
        const string Package = "com.tonysebastian.kunnimanikkavu";

        public static void Apply()
        {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, Package);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            SignedByOneKey();
            PlayerSettings.Android.optimizedFramePacing = true; // each picture as long on the screen as the next (P-0082)
            OnItsSide();
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            EditorUserBuildSettings.buildAppBundle = false;
            DirectionsAsTheyAre();
            Debug.Log("IDUKKI_ANDROID settings applied: " + Package);
        }

        // Test builds are all signed by one key, or a new version could not go over the old one (P-0120; Tools/dev/signing.sh). Without the file, as in a copy
        // of this repository, by a key of the moment. The password is the one that every debug key has; what is kept secret is the file.
        static void SignedByOneKey()
        {
            const string EveryDebugKeys = "android";
            string key = System.IO.Path.GetFullPath("../.signing/android-debug.keystore");
            bool ours = System.IO.File.Exists(key);
            PlayerSettings.Android.useCustomKeystore = ours;
            if (ours)
            {
                PlayerSettings.Android.keystoreName = key;
                PlayerSettings.Android.keystorePass = EveryDebugKeys;
                PlayerSettings.Android.keyaliasName = "androiddebugkey";
                PlayerSettings.Android.keyaliasPass = EveryDebugKeys;
            }

            Debug.Log("IDUKKI_ANDROID signed by " + (ours ? "the key of our test builds" : "a key of the moment"));
        }

        /// <summary>The screen lies on its side, whichever side that is.</summary>
        internal static void OnItsSide()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
        }

        // Unity packs directions and picture coordinates of a build's shapes to half their size. Not on a phone (P-0068).
        internal static void DirectionsAsTheyAre()
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            settings.FindProperty("VertexChannelCompressionMask").intValue = 0;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
