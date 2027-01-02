namespace OpenWorld.Rules.Body
{
    /// <summary>How a person's health comes back: the figures that are tuned, handed in by whoever owns the person.</summary>
    public readonly struct HealthSpec
    {
        /// <summary>Seconds without harm before health starts to come back.</summary>
        public readonly float RestsFor;

        /// <summary>Health that comes back each second.</summary>
        public readonly float ComesBackPerSecond;

        /// <summary>Health comes back by itself only up to this.</summary>
        public readonly float ComesBackTo;

        /// <summary>Seconds he lies knocked out before he comes round.</summary>
        public readonly float DownFor;

        public HealthSpec(float restsFor, float comesBackPerSecond, float comesBackTo, float downFor)
        {
            RestsFor = restsFor;
            ComesBackPerSecond = comesBackPerSecond;
            ComesBackTo = comesBackTo;
            DownFor = downFor;
        }

        /// <summary>The player's: six seconds of rest, then two and a half a second up to half; knocked out for three and a half seconds.</summary>
        public static HealthSpec Player => new HealthSpec(6f, 2.5f, 50f, 3.5f);
    }
}
