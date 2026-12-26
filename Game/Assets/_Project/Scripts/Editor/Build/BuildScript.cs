using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.Build
{
    /// <summary>One entry point per platform, used by people (menu) and by CI (-executeMethod). Output: &lt;repo&gt;/Builds/&lt;Platform&gt;/.</summary>
    public static class BuildScript
    {
        const string ProductName = "Idukki Open World";

        [MenuItem("Idukki/Build/Windows 64-bit")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Windows", "IdukkiOpenWorld.exe");

        /// <summary>CI entry point: rebuild the world from WorldData, then build Windows.</summary>
        public static void ImportAndBuildWindows() { World.WorldImporter.Import("perinjamkutty", "highrange", "Perinjamkutty"); BuildWindows(); }

        [MenuItem("Idukki/Build/Linux 64-bit")]
        public static void BuildLinux() => Build(BuildTarget.StandaloneLinux64, "Linux", "IdukkiOpenWorld.x86_64");

        static void Build(BuildTarget target, string folder, string fileName)
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", folder));
            PlayerSettings.productName = ProductName; PlayerSettings.companyName = "Tony Sebastian";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900; PlayerSettings.resizableWindow = true;
            // One graphics API per platform: DirectX 11 runs on every Windows PC this game targets, and each extra API doubles shader compile time and build size.
            if (target == BuildTarget.StandaloneWindows64) { PlayerSettings.SetUseDefaultGraphicsAPIs(target, false); PlayerSettings.SetGraphicsAPIs(target, new[] { GraphicsDeviceType.Direct3D11 }); }
            if (target == BuildTarget.StandaloneLinux64) { PlayerSettings.SetUseDefaultGraphicsAPIs(target, false); PlayerSettings.SetGraphicsAPIs(target, new[] { GraphicsDeviceType.OpenGLCore }); }
            // -idukki-strict: a missing shader variant draws as an error instead of being silently replaced. For verification builds after stripping changes.
            PlayerSettings.strictShaderVariantMatching = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-idukki-strict") >= 0;
            var scenes = System.Array.ConvertAll(EditorBuildSettings.scenes, s => s.path);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = scenes, locationPathName = Path.Combine(root, fileName), target = target, options = BuildOptions.None });
            Debug.Log($"IDUKKI_BUILD {report.summary.result} {target} size={report.summary.totalSize} errors={report.summary.totalErrors} -> {root}");
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 2);
        }
    }
}
