namespace OpenWorld.Rules.Display
{
    /// <summary>
    /// The start of the game (the owner, 2027-01-02): its name stands on the screen and nothing is heard. Behind it the world comes, the eye goes once round so
    /// that everything has been drawn before it is seen, and the level of graphics is found; only then is the picture shown. It never waits for ever.
    /// </summary>
    public sealed class StartUp
    {
        /// <summary>So long the eye goes round, in seconds of drawn pictures.</summary>
        public const float GoesRoundFor = 4f;

        /// <summary>The level is looked for so long at the most.</summary>
        public const float LooksForALevel = 14f;

        /// <summary>Once the world is there it is shown after this, whatever is still missing: a slow machine is not kept waiting.</summary>
        public const float AtMost = 40f;

        /// <summary>The picture comes, and the sound with it, in this time.</summary>
        public const float OpensIn = 0.9f;

        const float LongestPicture = 0.1f; // one that took longer counts as this, so that none of the directions is left out
        const float RoundASecond = 360f / GoesRoundFor;
        const float ShareOfTheWorld = 0.4f;
        const float WorldTakes = 8f;

        float _waited;
        float _round;
        float _measured;
        float _since;
        float _opened;

        public enum Stage
        {
            /// <summary>The world is on its way.</summary>
            World,

            /// <summary>It is there; the eye goes round.</summary>
            Round,

            /// <summary>The level of graphics is looked for.</summary>
            Level,

            /// <summary>The picture comes.</summary>
            Opens,

            Done,
        }

        public Stage Now { get; private set; }

        /// <summary>The level may be measured: not before everything has been drawn once.</summary>
        public bool Measures => Now == Stage.Level;

        /// <summary>Where the eye looks, in degrees from north.</summary>
        public float Heading => (_round + _measured) * RoundASecond % 360f;

        /// <summary>How much of the sheet over the picture is there: 1 all, 0 none. The sound is as loud as it is gone.</summary>
        public float Covers => Now == Stage.Done ? 0f : 1f - Maths.Clamp(_opened / OpensIn, 0f, 1f);

        /// <summary>How far it is, 0 to 1, for the line under the name. It never goes back.</summary>
        public float Progress =>
            Now == Stage.World ? ShareOfTheWorld * Maths.Clamp(_waited / WorldTakes, 0f, 0.95f)
            : Now == Stage.Round ? Maths.Lerp(ShareOfTheWorld, 0.7f, _round / GoesRoundFor)
            : Now == Stage.Level ? Maths.Lerp(0.7f, 1f, Maths.Clamp(_measured / (LooksForALevel * 0.5f), 0f, 1f))
            : 1f;

        /// <summary>A picture has been drawn.</summary>
        /// <param name="world">The world round him is there.</param>
        /// <param name="level">The level of graphics is found, or he chose it himself.</param>
        public void Step(bool world, bool level, float dt)
        {
            float counted = System.MathF.Min(dt, LongestPicture);
            switch (Now)
            {
                case Stage.World:
                    _waited += dt;
                    Now = world ? Stage.Round : Stage.World;
                    return;
                case Stage.Round:
                    _round += counted;
                    Now = _round >= GoesRoundFor ? Stage.Level : Stage.Round;
                    break;
                case Stage.Level:
                    _measured += dt;
                    Now = level || _measured >= LooksForALevel ? Stage.Opens : Stage.Level;
                    break;
                case Stage.Opens:
                    _opened += counted;
                    Now = _opened >= OpensIn ? Stage.Done : Stage.Opens;
                    return;
                default:
                    return;
            }

            _since += dt;
            if (_since > AtMost)
            {
                Now = Stage.Opens;
            }
        }
    }
}
