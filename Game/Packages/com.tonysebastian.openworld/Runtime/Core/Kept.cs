using Unity.Scripting.LifecycleManagement;

namespace OpenWorld.Core
{
    /// <summary>What the world may know of the saved game: whether it is the player's own, and the hour. What else a game keeps is its own affair.</summary>
    public interface IKept
    {
        /// <summary>His own game, and not one that a test or a picture is made with.</summary>
        bool IsHisOwn { get; }

        /// <summary>The time of day, hours since midnight.</summary>
        float Hour { get; set; }
    }

    /// <summary>Where the world finds the saved game. Without one it is his own, and what is told to it is forgotten.</summary>
    public static class Kept
    {
        sealed class Nothing : IKept
        {
            public bool IsHisOwn => true;
            public float Hour { get; set; }
        }

        [NoAutoStaticsCleanup]
        public static IKept Game { get; set; } = new Nothing();
    }
}
