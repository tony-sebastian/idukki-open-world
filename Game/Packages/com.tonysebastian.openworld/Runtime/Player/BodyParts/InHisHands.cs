using Unity.Scripting.LifecycleManagement;

namespace OpenWorld.Player
{
    /// <summary>What he strikes with now: the urumi, his fists, or nothing.</summary>
    public static partial class InHisHands
    {
        /// <summary>He is at it, and turns to where he strikes.</summary>
        public static bool Strikes => Sword is { Aiming: true } || Bare is { Aiming: true };

        /// <summary>The movement they ask of his body; null for none. The sword goes first.</summary>
        public static string Clip => Sword?.Clip ?? Bare?.Clip;

        /// <summary>How far the sword's stroke turns him, in degrees.</summary>
        public static float Turn => Sword is { Aiming: true } s ? s.Turn : 0f;

        /// <summary>How far a leaping stroke lifts him off the ground, in metres.</summary>
        public static float Lift => Sword is { Aiming: true } s ? s.Lift : 0f;

        public static bool FistRight => Sword is { Drawn: true } || Bare is { Aiming: true };

        public static bool FistLeft => Sword is not { Drawn: true } && Bare is { Aiming: true };

        /// <summary>His sword and his fists say themselves when they are there.</summary>
        [AutoStaticsCleanup]
        public static IStrikes Sword { get; set; }

        [AutoStaticsCleanup]
        public static IStrikes Bare { get; set; }
    }
}
