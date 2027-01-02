using Unity.Scripting.LifecycleManagement;

namespace OpenWorld.Core
{
    /// <summary>
    /// Between the picture and what lies below it. Rendering says here which level it draws; the world says here what its weather asks of the picture, and
    /// Rendering does it. Neither needs to know the other.
    /// </summary>
    public static partial class Drawn
    {
        /// <summary>The level of graphics, 0 (Extra Low) and up; none before one is drawn: in the editor, in a test.</summary>
        [AutoStaticsCleanup]
        public static int? Level { get; set; }

        /// <summary>A phone or a tablet.</summary>
        [AutoStaticsCleanup]
        public static bool Phone { get; set; }

        /// <summary>How strong the sun's beams in the air are; 0: none.</summary>
        [AutoStaticsCleanup]
        public static float Beams { get; set; }

        /// <summary>How many stops his eyes open under dark cloud.</summary>
        [AutoStaticsCleanup]
        public static float EyesOpen { get; set; }

        /// <summary>The roads are wet enough to mirror what stands beside them.</summary>
        [AutoStaticsCleanup]
        public static bool RoadsMirror { get; set; }
    }
}
