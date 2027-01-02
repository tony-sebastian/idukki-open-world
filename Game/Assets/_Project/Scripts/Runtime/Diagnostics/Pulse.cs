using System.Globalization;
using Idukki.Player;
using OpenWorld.Core;
using OpenWorld.Rendering;
using OpenWorld.Rules.Diagnostics;
using OpenWorld.Vehicles;
using OpenWorld.World;
using UnityEngine;
using UnityEngine.Profiling;

namespace Idukki.Diagnostics
{
    /// <summary>
    /// The log's steady pulse: one line every few seconds saying how fast the game runs, how much memory it holds, where the player
    /// is and what the world is doing. Read down a log, it shows when things went wrong and what was happening just before.
    /// </summary>
    public static class Pulse
    {
        /// <summary>Seconds between two lines.</summary>
        public const float Every = 5f;

        public static void Write(FrameSummary frames)
        {
            GameLog.Say(
                "pulse",
                LogLine.Number(frames.PerSecond)
                    + " fps, frame "
                    + LogLine.Number(frames.AverageMilliseconds)
                    + " ms, worst "
                    + LogLine.Number(frames.WorstMilliseconds)
                    + " ms, slow "
                    + frames.Slow
                    + "/"
                    + frames.Frames
                    + " | memory "
                    + LogLine.Megabytes(Profiler.GetTotalAllocatedMemoryLong())
                    + " of "
                    + LogLine.Megabytes(Profiler.GetTotalReservedMemoryLong())
                    + ", scripts "
                    + LogLine.Megabytes(System.GC.GetTotalMemory(false))
                    + " | "
                    + Player()
                    + " | "
                    + World()
                    + " | menu "
                    + (GameState.MenuOpen ? "open" : "closed")
                    + ", time scale "
                    + LogLine.Number(Time.timeScale)
                    + ", errors "
                    + GameLog.Errors
                    + ", warnings "
                    + GameLog.Warnings
            );
        }

        /// <summary>On foot or in which vehicle, how fast, and where the camera is.</summary>
        public static string Player()
        {
            Camera eye = Camera.main;
            string where = eye ? "camera " + eye.transform.position.ToString("0", CultureInfo.InvariantCulture) : "no camera";
            PlayerSession he = PlayerSession.Instance;
            if (!he)
            {
                return "no player, " + where;
            }

            VehicleController vehicle = he.Vehicle;
            if (!vehicle)
            {
                return "on foot, " + where;
            }

            return "in " + vehicle.name + " at " + LogLine.Number(vehicle.SpeedKmh) + " km/h gear " + vehicle.Gear + ", " + where;
        }

        /// <summary>The vehicle he drives, or nothing on foot. Compared frame to frame to see him get in and out.</summary>
        public static VehicleController Vehicle() => PlayerSession.Instance ? PlayerSession.Instance.Vehicle : null;

        /// <summary>The weather as a number, -1 before there is any. Compared frame to frame to see it change.</summary>
        public static int WeatherNow() => Weather.Instance ? (int)Weather.Instance.Now : -1;

        /// <summary>The graphics level as a number, -1 before there is one.</summary>
        public static int LevelNow() => QualityLevels.Instance ? (int)QualityLevels.Instance.Current : -1;

        /// <summary>The graphics level, the weather, the hour and how much of the world is loaded.</summary>
        public static string World()
        {
            string level = QualityLevels.Instance
                ? QualityLevels.Instance.Current + " at " + LogLine.Number(QualityLevels.Instance.Fps) + " fps measured"
                : "no level";
            string weather = Weather.Instance ? Weather.Instance.Now.ToString() : "no weather";
            string hour = Daylight.Instance ? LogLine.Number(Daylight.Instance.Hour) + " h" : "no clock";
            string ready = WorldStreamer.Instance ? (WorldStreamer.Instance.Ready ? "ground ready" : "ground loading") : "no streamer";
            return "level " + level + ", " + weather + ", " + hour + ", squares " + WorldTile.Loaded.Count + ", " + ready;
        }
    }
}
