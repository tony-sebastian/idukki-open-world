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
        const string ProductName = Rules.GameName.Title;

        [MenuItem("OpenWorld/Build/Windows 64-bit")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Windows", "IdukkiOpenWorld.exe");

        /// <summary>CI entry point: rebuild the world from WorldData, then build Windows.</summary>
        public static void ImportAndBuildWindows()
        {
            World.WorldImporter.ImportAll();
            BuildWindows();
        }

        [MenuItem("OpenWorld/Build/Linux 64-bit")]
        public static void BuildLinux() => Build(BuildTarget.StandaloneLinux64, "Linux", "IdukkiOpenWorld.x86_64");

        [MenuItem("OpenWorld/Build/macOS")]
        public static void BuildMac() => Build(BuildTarget.StandaloneOSX, "macOS", "IdukkiOpenWorld.app");

        [MenuItem("OpenWorld/Build/Android")]
        public static void BuildAndroid()
        {
            AndroidSettings.Apply();
            Build(BuildTarget.Android, "Android", "IdukkiOpenWorld.apk");
        }

        /// <summary>For an iPhone Unity makes a project for Apple's Xcode; a Mac builds the app from it (Tools/ci/try_game.sh).</summary>
        [MenuItem("OpenWorld/Build/iPhone")]
        public static void BuildIos()
        {
            IosSettings.Apply();
            Build(BuildTarget.iOS, "iOS", "Xcode");
        }

        // Which commit a build was made from and when, for the first line of the game's log (Diagnostics/StartReport). Under Generated, which is never
        // committed.
        static void Stamp()
        {
            string commit = System.Environment.GetEnvironmentVariable("GITHUB_SHA");
            string state = "";
            if (string.IsNullOrEmpty(commit))
            {
                commit = Git("rev-parse HEAD");
                state = Git("status --porcelain --untracked-files=no").Length > 0 ? " with local changes" : "";
            }
            string name = commit.Length >= 10 ? commit.Substring(0, 10) + state : "unknown commit";
            string folder = "Assets/_Project/Generated/Resources";
            Directory.CreateDirectory(folder);
            File.WriteAllText(
                Path.Combine(folder, "build-stamp.txt"),
                name
                    + ", built "
                    + System.DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture)
                    + " UTC"
            );
            AssetDatabase.Refresh();
        }

        static string Git(string arguments)
        {
            try
            {
                var start = new System.Diagnostics.ProcessStartInfo("git", arguments)
                {
                    WorkingDirectory = Application.dataPath,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                };
                using var git = System.Diagnostics.Process.Start(start);
                string said = git.StandardOutput.ReadToEnd();
                git.WaitForExit(5000);
                return git.ExitCode == 0 ? said.Trim() : "";
            }
            catch (System.Exception)
            {
                return "";
            } // no git on this machine: the stamp says so
        }

        static void Build(BuildTarget target, string folder, string fileName)
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", folder));
            PlayerSettings.productName = ProductName;
            PlayerSettings.companyName = "Tony Sebastian";
            PlayerSettings.enableFrameTimingStats = true; // "Measure this device" reads what the graphics chip takes, on every platform
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.resizableWindow = true;
            // One graphics API per platform: DirectX 11 runs on every Windows PC this game targets, and each extra API doubles shader compile time and build
            // size.
            if (target == BuildTarget.StandaloneWindows64)
            {
                PlayerSettings.SetUseDefaultGraphicsAPIs(target, false);
                PlayerSettings.SetGraphicsAPIs(target, new[] { GraphicsDeviceType.Direct3D11 });
            }
            if (target == BuildTarget.StandaloneLinux64)
            {
                PlayerSettings.SetUseDefaultGraphicsAPIs(target, false);
                PlayerSettings.SetGraphicsAPIs(target, new[] { GraphicsDeviceType.OpenGLCore });
            }
            if (target == BuildTarget.StandaloneOSX)
            {
                PlayerSettings.SetUseDefaultGraphicsAPIs(target, false);
                PlayerSettings.SetGraphicsAPIs(target, new[] { GraphicsDeviceType.Metal });
            }
            // -idukki-strict: a missing shader variant draws as an error instead of being silently replaced. For verification builds after stripping changes.
            PlayerSettings.strictShaderVariantMatching =
                System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-idukki-strict") >= 0;
            Stamp();
            var scenes = System.Array.ConvertAll(EditorBuildSettings.scenes, s => s.path);
            var report = BuildPipeline.BuildPlayer(
                new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = Path.Combine(root, fileName),
                    target = target,
                    options = BuildOptions.CompressWithLz4HC,
                }
            );
            foreach (BuildStep step in report.steps)
            {
                foreach (BuildStepMessage said in step.messages)
                {
                    if (said.type is LogType.Error or LogType.Exception)
                    {
                        Debug.Log($"IDUKKI_WHY {step.name}: {said.content}");
                    }
                }
            }

            Debug.Log(
                $"IDUKKI_BUILD {report.summary.result} {target} size={report.summary.totalSize} errors={report.summary.totalErrors} -> {root}"
            );
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(report.summary.result == BuildResult.Succeeded && report.summary.totalErrors == 0 ? 0 : 2);
            }
        }
    }
}
