using System;

namespace OpenWorld.Rules.Display
{
    /// <summary>What is said of the graphics levels in the settings: for a computer and for a phone.</summary>
    public static class QualityWords
    {
        /// <summary>Auto first, then the levels from the lowest.</summary>
        static readonly string[] OnAComputer =
        {
            "Finds what runs smoothly",
            "Oldest laptops",
            "Built-in graphics",
            "Entry graphics card",
            "Gaming PC",
            "Farthest view, finest shadows",
            "RTX 4080, 5080 and above",
        };

        static readonly string[] OnAPhone =
        {
            "Finds what runs smoothly",
            "Oldest phones",
            "Simple phones",
            "Good phones",
            "Fast phones",
            "The fastest; uses the battery",
        };

        /// <param name="choice">-1 for Auto, otherwise the level.</param>
        public static string Note(int choice, bool phone)
        {
            return (phone ? OnAPhone : OnAComputer)[choice + 1];
        }

        /// <summary>The name on Auto's own button: with the level it has found, while it is on.</summary>
        public static string Auto(bool on, string level) => on ? $"Auto: {level}" : "Auto";

        /// <summary>In the corner of the game: "31 fps, High".</summary>
        public static string Corner(float fps, bool automatic, string level)
        {
            string pace = fps > 0f ? (int)Math.Round(fps) + " fps" : "... fps";
            return automatic ? $"{pace}, Auto: {level}" : $"{pace}, {level}";
        }

        /// <summary>Before it while a recording goes on (less than nothing: none does).</summary>
        public static string Recorded(float seconds) =>
            seconds < 0f ? "" : $"Recording {OpenWorld.Rules.Diagnostics.RideRecord.Clock(seconds)}   ";

        /// <summary>The frame rate in words.</summary>
        public static string Rate(float fps)
        {
            if (fps <= 0f)
            {
                return "measuring the frame rate";
            }

            int rate = (int)Math.Round(fps);
            return rate == 1 ? "1 frame a second" : rate + " frames a second";
        }

        public static string Status(bool automatic, string level, float fps)
        {
            if (automatic)
            {
                return $"Auto is using {level} on this device: {Rate(fps)}. It finds the highest level that runs smoothly.";
            }

            return $"{level}: {Rate(fps)}. A lower level draws less grass, nearer shadows and a softer picture.";
        }
    }
}
