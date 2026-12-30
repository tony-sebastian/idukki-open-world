namespace Idukki.Rules.Dress
{
    /// <summary>
    /// What a man has on and how he wears his mundu: let down to the ankle, which is how he goes about, or folded up and tucked at the
    /// front over the shirt. He folds it to run, jump, climb or swim, and it is never let down by itself.
    /// </summary>
    public sealed class Wearing
    {
        /// <summary>Slower than this he stands, in metres a second.</summary>
        public const float StandingBelow = 0.3f;

        /// <summary>He has a mundu on.</summary>
        public bool HasMundu { get; private set; }

        /// <summary>He has a shirt on.</summary>
        public bool HasShirt { get; private set; }

        /// <summary>His mundu is folded up.</summary>
        public bool Folded { get; private set; }

        /// <summary>He sits (at a wheel): what lies on top of his lap lies otherwise than when he stands.</summary>
        public bool Sitting { get; private set; }

        /// <summary>The movement of folding it up or letting it down, while it goes on.</summary>
        public Folding Movement { get; } = new Folding();

        public Wearing(bool mundu, bool shirt, bool folded)
        {
            HasMundu = mundu;
            HasShirt = shirt;
            Folded = folded;
        }

        /// <summary>What is to be drawn of him and his clothes as he is dressed now.</summary>
        public Shown Shown
        {
            get
            {
                return new Shown(HasMundu, Folded, HasShirt, Sitting, Movement);
            }
        }

        /// <summary>Folds the mundu up or lets it down.</summary>
        public void Fold(bool up)
        {
            Folded = up;
        }

        /// <summary>He does it with his hands: from this moment the mundu is on its way there.</summary>
        public void BeginToFold(bool up)
        {
            Folded = up;
            Movement.Begin(up);
        }

        /// <summary>Time passes for what his hands are doing. He does it standing: a step, or a seat, and it is over and done.</summary>
        /// <param name="dt">Seconds since the last moment.</param><param name="speed">How fast he goes, in metres a second.</param>
        public void Pass(float dt, float speed)
        {
            Movement.Step(dt, speed < StandingBelow && HasMundu && !Sitting);
        }

        /// <summary>He sits down or gets up.</summary>
        public void Sit(bool sitting)
        {
            Sitting = sitting;
        }

        /// <summary>Takes the mundu or the shirt off, or puts it on again.</summary>
        public void Have(bool mundu, bool shirt)
        {
            HasMundu = mundu;
            HasShirt = shirt;
        }

        /// <summary>
        /// One moment of his day. Nobody runs in a mundu at the ankle: as soon as he does more than walk it is folded. His own key folds
        /// it and lets it down, only while he walks or stands.
        /// </summary>
        public void Step(bool walkingOrStanding, bool running, bool foldKey)
        {
            Step(walkingOrStanding, running, new DressKeys(foldKey, false, false));
        }

        /// <summary>
        /// The same moment with all his keys: one folds the mundu, one takes the shirt off or puts it on, one the mundu. Clothes are
        /// changed standing or at a walk, never at a run or in the air. A mundu put on again is let down.
        /// </summary>
        public void Step(bool walkingOrStanding, bool running, DressKeys keys)
        {
            bool doingMore = running || !walkingOrStanding;
            if (!doingMore && keys.Shirt) HasShirt = !HasShirt;
            if (!doingMore && keys.Mundu) PutOnOrTakeOffTheMundu();
            if (!HasMundu) return;
            if (doingMore)
            {
                Folded = true;
                return;
            }

            if (keys.Fold && !keys.Mundu) BeginToFold(!Folded);
        }

        void PutOnOrTakeOffTheMundu()
        {
            HasMundu = !HasMundu;
            Folded = false;
        }
    }
}
