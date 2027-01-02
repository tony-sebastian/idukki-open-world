namespace OpenWorld.Rules.Picture
{
    /// <summary>
    /// How Auto goes over from one level to another while he plays: over some seconds, in steps too small to be felt
    /// (the owner, 2027-01-02: "slowly ease into it ... I should not feel"). All at once the picture stood still for most of a second, and the
    /// shadows and the grass jumped. A level he chooses himself comes at once: he waits for it in the menu.
    /// </summary>
    public sealed class LevelEase
    {
        /// <summary>It takes so long, in seconds.</summary>
        public const float Takes = 6f;

        /// <summary>A step comes every so many seconds.</summary>
        public const float StepsEvery = 0.25f;

        /// <summary>The sharpness changes by no more than this at a time: each change makes the picture's memory anew.</summary>
        public const float SharpBy = 0.05f;

        PictureLevel _from;
        PictureLevel _to;
        float _gone = Takes;
        float _wait;
        float _sharpTo = 1f;

        /// <summary>What is drawn now.</summary>
        public PictureLevel Now { get; private set; }

        /// <summary>The share of the level's own points that is drawn now.</summary>
        public float Sharpness { get; private set; } = 1f;

        /// <summary>It is on its way; what is measured meanwhile says nothing about either level.</summary>
        public bool Goes => _gone < Takes || Sharpness != _sharpTo;

        /// <summary>At once.</summary>
        public void Set(PictureLevel level, float sharpness)
        {
            Now = _from = _to = level;
            Sharpness = _sharpTo = sharpness;
            _gone = Takes;
        }

        /// <summary>Little by little, from what is drawn now.</summary>
        public void GoTo(PictureLevel level, float sharpness)
        {
            if (Now == null)
            {
                Set(level, sharpness);
                return;
            }

            _sharpTo = sharpness;
            if (ReferenceEquals(level, _to))
            {
                return;
            }

            _from = Now;
            _to = level;
            _gone = 0f;
        }

        /// <summary>A moment more.</summary>
        /// <returns>Something has changed with it.</returns>
        public bool Step(float dt)
        {
            _wait -= dt;
            if (!Goes || _wait > 0f)
            {
                return false;
            }

            _wait = StepsEvery;
            if (_gone < Takes)
            {
                _gone += StepsEvery;
                Now = PictureLevel.Between(_from, _to, _gone / Takes);
            }

            // Less sharp is a help and comes first; sharper again waits until there is less to draw.
            if (_sharpTo < Sharpness || _gone >= Takes)
            {
                Sharpness = Maths.Towards(Sharpness, _sharpTo, SharpBy);
            }

            return true;
        }
    }
}
