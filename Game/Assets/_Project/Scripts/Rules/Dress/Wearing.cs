namespace Idukki.Rules.Dress
{
    /// <summary>
    /// What a man has on and how he wears his mundu: let down to the ankle, which is how he goes about, or folded up and tucked at the front over
    /// the shirt. That is the player's choice, by its own button (owner, 2026-12-31): nothing folds it and nothing lets it down by itself. At the
    /// ankle it holds his legs, so he runs slower in it. Only while he climbs, rolls or swims is it up for that long, and then as it was.
    /// </summary>
    public sealed class Wearing
    {
        /// <summary>Slower than this he stands, in metres a second.</summary>
        public const float StandingBelow = 0.3f;

        /// <summary>The share of his running pace that a mundu at the ankle leaves him.</summary>
        public const float RunsAtTheAnkle = 0.70f;

        /// <summary>He has a mundu on.</summary>
        public bool HasMundu { get; private set; }

        /// <summary>He has a shirt on.</summary>
        public bool HasShirt { get; private set; }

        /// <summary>His mundu is up now: because he folded it, or for as long as what he does cannot be done in it.</summary>
        public bool Folded => _folded || _upForNow || Astride;

        bool _folded;
        bool _upForNow;

        /// <summary>He sits (at a wheel): what lies on top of his lap lies otherwise than when he stands.</summary>
        public bool Sitting { get; private set; }

        /// <summary>Astride a motorcycle: a mundu is one cloth round both legs, so tank and seat push it up over his thighs, however long it was.</summary>
        public bool Astride { get; private set; }

        /// <summary>
        /// One can look in under his folded mundu: the eye is low, or he swims, climbs or rolls. Then his legs and his boxer are there; else they are
        /// not drawn.
        /// </summary>
        public bool LookedUnder => _eyeIsLow || _upForNow;

        bool _eyeIsLow;
        const float LowEye = 0.75f; // metres over his feet: a folded mundu ends at 0.5 to 0.6
        const float LowEnds = 0.85f; // not to and fro at the border

        /// <summary>The movement of folding it up or letting it down, while it goes on.</summary>
        public Folding Movement { get; } = new Folding();

        public Wearing(bool mundu, bool shirt, bool folded)
        {
            HasMundu = mundu;
            HasShirt = shirt;
            _folded = folded;
        }

        /// <summary>His hands are at it: his feet stand.</summary>
        public bool HoldsHim
        {
            get { return Movement.Going; }
        }

        /// <summary>The share of his pace that his clothes leave him.</summary>
        public float Pace(bool running)
        {
            if (HoldsHim)
            {
                return 0f;
            }

            return running && HasMundu && !Folded ? RunsAtTheAnkle : 1f;
        }

        /// <summary>What is to be drawn of him and his clothes as he is dressed now.</summary>
        public Shown Shown
        {
            get { return new Shown(HasMundu, Folded, HasShirt, Sitting, Movement, Astride, LookedUnder); }
        }

        /// <summary>Folds the mundu up or lets it down, at once.</summary>
        public void Fold(bool up)
        {
            _folded = up;
        }

        /// <summary>He does it with his hands: from this moment the mundu is on its way there.</summary>
        public void BeginToFold(bool up)
        {
            _folded = up;
            Movement.Begin(up);
        }

        /// <summary>He can sit down with a leg on either side: no mundu, or one that is folded up and out of his hands.</summary>
        public bool ReadyToRide => !HasMundu || (_folded && !HoldsHim);

        /// <summary>He folds it up to get on a motorcycle, and is quick about it.</summary>
        public void FoldToRide()
        {
            if (ReadyToRide || (HoldsHim && Movement.Up))
            {
                return;
            }

            BeginToFold(true);
            Movement.Hurry();
        }

        /// <summary>Time passes for what his hands are doing.</summary>
        /// <param name="dt">Seconds since the last moment.</param><param name="handsFree">He has nothing else to do with them.</param>
        public void Pass(float dt, bool handsFree = true)
        {
            Movement.Step(dt, handsFree && HasMundu && !Sitting);
        }

        /// <summary>Where he is looked at from.</summary>
        /// <param name="over">How high the eye is over his feet, in metres.</param>
        public void SeenFrom(float over) => _eyeIsLow = over < (_eyeIsLow ? LowEnds : LowEye);

        /// <summary>He sits down or gets up.</summary>
        /// <param name="astride">With a leg on either side of what he sits on.</param>
        public void Sit(bool sitting, bool astride = false)
        {
            Sitting = sitting;
            Astride = sitting && astride;
        }

        /// <summary>Takes the mundu or the shirt off, or puts it on again.</summary>
        public void Have(bool mundu, bool shirt)
        {
            HasMundu = mundu;
            HasShirt = shirt;
        }

        /// <summary>
        /// One moment of his day with his keys: one folds the mundu or lets it down, one takes the shirt off or puts it on, one the mundu. All of it
        /// on his feet only. A mundu put on again is let down.
        /// </summary>
        /// <param name="wants">What he is doing and what he means to do.</param>
        public void Step(OnFootNow wants, DressKeys keys)
        {
            _upForNow = HasMundu && wants.HandsAndFeet;
            if (!wants.OnHisFeet)
            {
                Movement.End();
                return;
            }

            if (wants.MeansToGo)
            {
                Movement.Hurry();
            }

            if (!wants.Running && keys.Shirt)
            {
                HasShirt = !HasShirt;
            }

            if (!wants.Running && keys.Mundu)
            {
                PutOnOrTakeOffTheMundu();
            }

            if (HasMundu && keys.Fold && !keys.Mundu)
            {
                BeginToFold(!_folded);
            }
        }

        void PutOnOrTakeOffTheMundu()
        {
            HasMundu = !HasMundu;
            _folded = false;
        }
    }
}
