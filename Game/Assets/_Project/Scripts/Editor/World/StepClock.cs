using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace Idukki.Editor.World
{
    /// <summary>How long each step of the import takes over all squares together: the IDUKKI_CLOCK line at its end. Look there before making anything
    /// faster.</summary>
    public static class StepClock
    {
        static readonly Dictionary<string, double> Seconds = new Dictionary<string, double>();
        static readonly Stopwatch Watch = new Stopwatch();

        public static void Begin()
        {
            Seconds.Clear();
            Watch.Restart();
        }

        /// <summary>The time since the last call belongs to this step.</summary>
        public static void Lap(string step)
        {
            Seconds.TryGetValue(step, out double s);
            Seconds[step] = s + Watch.Elapsed.TotalSeconds;
            Watch.Restart();
        }

        public static string Report() => string.Join(", ", Seconds.OrderByDescending(s => s.Value).Select(s => $"{s.Key} {s.Value:0.0} s"));
    }
}
