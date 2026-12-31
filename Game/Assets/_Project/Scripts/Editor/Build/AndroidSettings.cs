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
            PlayerSettings.Android.useCustomKeystore = false; // signed with a debug key until he has an account for a shop
            PlayerSettings.Android.optimizedFramePacing = true; // each picture as long on the screen as the next (P-0082)
            OnItsSide();
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            EditorUserBuildSettings.buildAppBundle = false;
            DirectionsAsTheyAre();
            Debug.Log("IDUKKI_ANDROID settings applied: " + Package);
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
