namespace OpenWorld.Rules.Body
{
    /// <summary>
    /// How a jump is seen: up from both feet where he stands, a long stride through the air at a run, and the knees that take up the landing
    /// when he comes down to stand.
    /// He leaves the ground at once when it is asked, so no clip shows him bending for it first.
    /// </summary>
    public sealed class ShownJump
    {
        public const string OnTheSpot = "Jump";
        public const string AtARun = "Leap";
        public const string ComesDown = "JumpLand";

        const float RunsFrom = 2.5f;
        const float InTheAirAtMost = 0.8f; // a jump on the level is over by then; longer is a fall
        const float TakesItUpFor = 0.55f;
        const float StandsBelow = 0.6f;

        string _shown;
        float _for;

        /// <param name="jumps">He has jumped and is on his way up or over the top.</param>
        /// <param name="falls">He is off the ground and going down.</param>
        /// <param name="over">How fast he goes over the ground, in metres a second.</param>
        /// <param name="otherwise">What is seen when it is no jump.</param>
        public string Step(float seconds, bool jumps, bool falls, float over, string otherwise)
        {
            _for += seconds;
            bool inTheAir = _shown == OnTheSpot || _shown == AtARun;
            if (jumps && !inTheAir)
            {
                Begin(over > RunsFrom ? AtARun : OnTheSpot);
            }
            else if (inTheAir && falls && _for > InTheAirAtMost)
            {
                _shown = null;
            }
            else if (inTheAir && !jumps && !falls)
            {
                Lands(over, otherwise);
            }
            else if (_shown == ComesDown && (_for > TakesItUpFor || over > StandsBelow || otherwise != null))
            {
                _shown = null;
            }

            return _shown ?? otherwise;
        }

        void Lands(float over, string otherwise)
        {
            bool stands = _shown == OnTheSpot && over < StandsBelow && otherwise == null;
            if (stands)
            {
                Begin(ComesDown);
            }
            else
            {
                _shown = null;
            }
        }

        void Begin(string what)
        {
            _shown = what;
            _for = 0f;
        }
    }
}
