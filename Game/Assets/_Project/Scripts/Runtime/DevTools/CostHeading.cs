using System.Collections.Generic;
using System.Linq;
using Idukki.Diagnostics;
using Idukki.Player;
using OpenWorld.Rendering;
using OpenWorld.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Idukki.DevTools
{
    /// <summary>
    /// The head of a measurement: which build, which device and how warm, which settings, and where he stood.
    /// With it a file can be read by itself, months later (the owner, 2027-01-01: "the text file itself, you should be able to know which commit it was from").
    /// </summary>
    static class CostHeading
    {
        /// <summary>The commit, short enough for a file's name.</summary>
        public static string Commit
        {
            get
            {
                string build = StartReport.Build();
                return build.Length >= 7 && build.Take(7).All(System.Uri.IsHexDigit) ? build.Substring(0, 7) : "editor";
            }
        }

        public static IEnumerable<string> Lines()
        {
            yield return $"Build: commit {StartReport.Build()}";
            yield return $"Game: version {Application.version}, {(Debug.isDebugBuild ? "development" : "release")}, Unity {Application.unityVersion}, "
                + $"{Application.platform}, {(System.IntPtr.Size == 8 ? "64" : "32")} bit";
            yield return $"When: {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}, {Time.realtimeSinceStartup / 60f:0.0} minutes after the start";
            yield return $"Device: {SystemInfo.deviceModel}, {SystemInfo.operatingSystem}, {SystemInfo.systemMemorySize} MB";
            yield return $"Processor: {SystemInfo.processorType}, {SystemInfo.processorCount} cores, {SystemInfo.processorFrequency} MHz";
            yield return $"Graphics: {SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsDeviceType}, {SystemInfo.graphicsMemorySize} MB, "
                + $"{SystemInfo.graphicsDeviceVersion}";
            Resolution display = Screen.currentResolution;
            yield return $"Screen: {Screen.width}x{Screen.height}, display {display.width}x{display.height} at {display.refreshRateRatio.value:0} Hz";
            yield return "Warmth before: " + Warmth.Now();
            yield return Settings();
            yield return Place();
        }

        /// <summary>How large the world is drawn on the level in force, and how its edges are smoothed.</summary>
        public static string Drawn()
        {
            return GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp
                ? $"{Screen.width * urp.renderScale:0}x{Screen.height * urp.renderScale:0}, {urp.msaaSampleCount} points for an edge"
                : "";
        }

        static string Settings()
        {
            QualityLevels levels = QualityLevels.Instance;
            return $"Settings: {QualityLevels.NameOf(levels.Current)}{(levels.Automatic ? " (chosen by Auto)" : "")}, "
                + $"{(QualityLevels.Phone ? "phone" : "computer")} levels, "
                + $"drawn {Drawn()}, vsync {QualitySettings.vSyncCount}";
        }

        static string Place()
        {
            Transform eye = Camera.main.transform;
            Vector3 at = eye.position;
            var flat = new Vector2(at.x, at.z);
            var names = Object.FindAnyObjectByType<MapNames>();
            string near =
                names && names.Entries.Length > 0 ? names.Entries.OrderBy(e => (e.At - flat).sqrMagnitude).First().Name : "no name near";
            var he = Object.FindAnyObjectByType<PlayerSession>();
            Weather sky = Weather.Instance;
            Daylight day = Daylight.Instance;
            return $"Place: near {near}, at ({at.x:0}, {at.y:0}, {at.z:0}), "
                + $"looking {eye.eulerAngles.y:0} degrees from north and {-Mathf.DeltaAngle(0f, eye.eulerAngles.x):0} up, "
                + $"{(he ? he.Current.ToString() : "nobody")}, {(day ? day.Hour : 0f):0.0} o'clock, {(sky ? $"{sky.Now}, wet {sky.Wet:0.0}" : "no weather")}";
        }
    }
}
