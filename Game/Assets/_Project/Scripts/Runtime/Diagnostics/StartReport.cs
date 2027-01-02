using System;
using System.Globalization;
using System.IO;
using Idukki.Core;
using OpenWorld.Core;
using OpenWorld.Rules.Diagnostics;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Idukki.Diagnostics
{
    /// <summary>
    /// What the game is and what it runs on, written once at the start of every log: which build, the PC, its graphics chip and
    /// driver, the screen, the graphics settings in force and every choice saved on this PC. Written at every level of detail,
    /// because a log without it cannot be read. It names no person and no PC: paths are the only place a user name can appear.
    /// </summary>
    public static class StartReport
    {
        const string Area = "start";

        static void Machine()
        {
            GameLog.Always(
                Area,
                "pc "
                    + SystemInfo.operatingSystem
                    + ", "
                    + SystemInfo.processorType
                    + " x"
                    + SystemInfo.processorCount
                    + ", memory "
                    + SystemInfo.systemMemorySize
                    + " MB, language "
                    + Application.systemLanguage
                    + " ("
                    + CultureInfo.CurrentCulture.Name
                    + ")"
            );
            GameLog.Always(
                Area,
                "graphics "
                    + SystemInfo.graphicsDeviceName
                    + " ("
                    + SystemInfo.graphicsDeviceVendor
                    + "), "
                    + SystemInfo.graphicsMemorySize
                    + " MB, "
                    + SystemInfo.graphicsDeviceType
                    + ", driver "
                    + SystemInfo.graphicsDeviceVersion
                    + ", shader level "
                    + SystemInfo.graphicsShaderLevel
                    + ", largest texture "
                    + SystemInfo.maxTextureSize
                    + ", threaded "
                    + SystemInfo.graphicsMultiThreaded
            );
        }

        public static void Write()
        {
            GameLog.Always(
                Area,
                "game "
                    + Application.productName
                    + " "
                    + Application.version
                    + ", build "
                    + Build()
                    + ", Unity "
                    + Application.unityVersion
                    + ", "
                    + Application.platform
                    + (Application.isEditor ? " (editor)" : "")
            );
            GameLog.Always(
                Area,
                "log file "
                    + (GameLog.FilePath ?? "none (no folder could be written)")
                    + ", detail "
                    + GameLog.Chosen
                    + ", local time "
                    + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
            );
            GameLog.Always(Area, "started with: " + string.Join(" ", Environment.GetCommandLineArgs()));
            Machine();
            Screen();
            Quality();
            Saved();
        }

        /// <summary>The window and the display it is on. Written again whenever either changes.</summary>
        public static void Screen()
        {
            Resolution display = UnityEngine.Screen.currentResolution;
            GameLog.Always(
                "screen",
                UnityEngine.Screen.width
                    + "x"
                    + UnityEngine.Screen.height
                    + " "
                    + UnityEngine.Screen.fullScreenMode
                    + ", display "
                    + display.width
                    + "x"
                    + display.height
                    + " at "
                    + LogLine.Number((float)display.refreshRateRatio.value)
                    + " Hz"
                    + ", dpi "
                    + LogLine.Number(UnityEngine.Screen.dpi)
                    + ", sizes offered "
                    + UnityEngine.Screen.resolutions.Length
                    + ", safe area "
                    + UnityEngine.Screen.safeArea
            );
        }

        /// <summary>The graphics settings in force. Written again whenever the level changes.</summary>
        public static void Quality()
        {
            string pipeline = "no render pipeline";
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                pipeline =
                    urp.name
                    + ", render scale "
                    + LogLine.Number(urp.renderScale)
                    + ", shadows to "
                    + LogLine.Number(urp.shadowDistance)
                    + " m in "
                    + urp.shadowCascadeCount
                    + " cascades, hdr "
                    + urp.supportsHDR
                    + ", msaa "
                    + urp.msaaSampleCount;
            }

            GameLog.Always(
                "graphics",
                "unity quality "
                    + QualitySettings.GetQualityLevel()
                    + " ("
                    + QualitySettings.names[QualitySettings.GetQualityLevel()]
                    + ")"
                    + ", vsync "
                    + QualitySettings.vSyncCount
                    + ", frame limit "
                    + Application.targetFrameRate
                    + ", lod bias "
                    + LogLine.Number(QualitySettings.lodBias)
                    + ", pipeline "
                    + pipeline
            );
        }

        /// <summary>Every choice saved on this PC. Written again whenever a setting changes.</summary>
        public static void Saved()
        {
            GameLog.Always(
                "saved",
                "graphics level "
                    + PlayerPrefs.GetInt("Idukki.Quality", -1)
                    + " (-1 is automatic), window "
                    + PlayerPrefs.GetInt("Idukki.Windowed", 0)
                    + ", size '"
                    + PlayerPrefs.GetString("Idukki.Resolution", "")
                    + "', keys changed "
                    + (PlayerPrefs.GetString("Idukki.Bindings", "").Length > 2)
            );
            GameLog.Always(
                "saved",
                "mouse "
                    + LogLine.Number(GameSettings.MouseSensitivity)
                    + ", invert "
                    + GameSettings.InvertLookY
                    + ", show fps "
                    + GameSettings.ShowFps
                    + ", malayalam letters "
                    + GameSettings.MalayalamLetters
                    + ", gore "
                    + GameSettings.Gore
                    + ", vehicle damage "
                    + GameSettings.VehicleDamage
                    + ", volumes "
                    + LogLine.Number(GameSettings.MasterVolume)
                    + " "
                    + LogLine.Number(GameSettings.EffectsVolume)
                    + " "
                    + LogLine.Number(GameSettings.NatureVolume)
                    + " "
                    + LogLine.Number(GameSettings.MusicVolume)
            );
            bool there = File.Exists(SaveGame.FilePath);
            GameLog.Always(
                "saved",
                "game file " + SaveGame.FilePath + (there ? ", " + new FileInfo(SaveGame.FilePath).Length + " bytes" : ", none yet")
            );
        }

        /// <summary>
        /// Which commit this build was made from, and when: the build writes it into Resources (Editor/Build/BuildScript). None in the editor.
        /// </summary>
        public static string Build()
        {
            var stamp = Resources.Load<TextAsset>("build-stamp");
            return stamp ? stamp.text.Trim() : "not stamped";
        }
    }
}
