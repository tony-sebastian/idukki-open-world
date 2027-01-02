using OpenWorld.Rules;

namespace Idukki.Rules.Dress
{
    /// <summary>
    /// The movement of folding the mundu up or letting it down: which of the two is going on and how far it has come. He stands for it; when he
    /// means to go on he does it quicker. If he has to do anything else with his hands it is over at once and the mundu is as it was going to be.
    /// </summary>
    public sealed class Folding
    {
        /// <summary>How long the kick, the hands and the tuck take, in seconds.</summary>
        public const float UpSeconds = 3.2f;

        /// <summary>The same, when he means to go on and is only waiting for it.</summary>
        public const float QuicklySeconds = 1.5f;

        /// <summary>How long it takes to pull it loose and for it to fall and hang still.</summary>
        public const float DownSeconds = 2.2f;

        /// <summary>The same, when he means to go on.</summary>
        public const float DownQuicklySeconds = 1.3f;

        /// <summary>His hands are at it.</summary>
        public bool Going { get; private set; }

        /// <summary>It is being folded up; otherwise it is being let down.</summary>
        public bool Up { get; private set; }

        /// <summary>He means to go on, and does it quicker.</summary>
        public bool Quickly { get; private set; }

        float _seconds;

        /// <summary>How far the movement has come: 0 as it begins, 1 as it ends.</summary>
        public float Part
        {
            get
            {
                if (!Going)
                {
                    return 1f;
                }

                return Maths.Clamp(_seconds / Takes, 0f, 1f);
            }
        }

        float Takes
        {
            get
            {
                if (!Up)
                {
                    return Quickly ? DownQuicklySeconds : DownSeconds;
                }

                return Quickly ? QuicklySeconds : UpSeconds;
            }
        }

        /// <summary>From here on quicker, from where his hands are now.</summary>
        public void Hurry()
        {
            if (!Going || Quickly)
            {
                return;
            }

            float part = Part;
            Quickly = true;
            _seconds = part * Takes;
        }

        /// <summary>He begins. What he was doing with it before is forgotten.</summary>
        public void Begin(bool up)
        {
            Quickly = false;
            Going = true;
            Up = up;
            _seconds = 0f;
        }

        /// <summary>One moment of it. <paramref name="handsFree"/>: he has nothing else to do with his hands.</summary>
        public void Step(float dt, bool handsFree)
        {
            if (!Going)
            {
                return;
            }

            _seconds += dt;
            if (!handsFree || Part >= 1f)
            {
                End();
            }
        }

        /// <summary>It is over, and the mundu is as it was going to be.</summary>
        public void End()
        {
            Going = false;
            Quickly = false;
        }
    }
}
