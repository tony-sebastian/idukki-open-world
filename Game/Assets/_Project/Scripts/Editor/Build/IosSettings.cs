using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.Build
{
    /// <summary>
    /// What an iPhone needs. Unity makes a project for Apple's Xcode; a Mac on GitHub builds the app from it, unsigned (Tools/ci/try_game.sh). To put it on a
    /// phone, or into the shop, somebody with an Apple account signs it (docs/BUILD.md).
    /// </summary>
    public static class IosSettings
    {
        const string Package = "com.tonysebastian.kunnimanikkavu";

        public static void Apply()
        {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, Package);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
            PlayerSettings.iOS.appleEnableAutomaticSigning = false;
            AndroidSettings.OnItsSide();
            AndroidSettings.DirectionsAsTheyAre();
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.iOS, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.iOS, new[] { GraphicsDeviceType.Metal });
            Debug.Log("IDUKKI_PHONE iPhone settings applied: " + Package);
        }
    }
}
