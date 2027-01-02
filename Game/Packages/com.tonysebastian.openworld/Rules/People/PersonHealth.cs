using System;

namespace OpenWorld.Rules.People
{
    /// <summary>What a cut, a blow or a vehicle does to somebody.</summary>
    public enum Harm
    {
        /// <summary>Nothing at all.</summary>
        None,

        /// <summary>He steps out of the way.</summary>
        StepsAside,

        /// <summary>He staggers.</summary>
        Reels,

        /// <summary>He is knocked down, and gets up again after a while.</summary>
        Falls,

        Dies,
    }

    /// <summary>What happens to somebody who lies on the ground.</summary>
    public enum Rising
    {
        Lies,

        /// <summary>He begins to get up now.</summary>
        GetsUp,

        /// <summary>He is on his way up.</summary>
        IsRising,

        /// <summary>He stands again.</summary>
        Stands,
    }

    /// <summary>
    /// How somebody takes it: the wounds, the blows and the fright. A child is never harmed by anything in the game: no blade cuts it, no
    /// blow meets it, and out of a vehicle's way it steps in time, however fast that comes.
    /// </summary>
    public sealed class PersonHealth
    {
        const float FallsAt = 100f;
        const float OnlyPushesBelow = 2.5f;

        readonly bool _child;
        readonly bool _police;
        readonly int _voice;
        float _wounds;
        float _hurt;
        float _downFor;
        float _rising;

        /// <param name="voice">His number: people differ by it.</param>
        public PersonHealth(bool child, bool police, int voice)
        {
            _child = child;
            _police = police;
            _voice = voice;
        }

        public bool Dead { get; private set; }

        /// <summary>Knocked down but alive, until he stands again.</summary>
        public bool Down => _downFor > 0f || _rising > 0f;

        /// <summary>What his wounds have left him of his legs and arms: a bad leg counts before a bad arm.</summary>
        public Goes Goes { get; private set; }

        /// <summary>He lies there, dead or alive.</summary>
        public bool Lies => Dead || Down;

        /// <summary>Seconds for which he still staggers.</summary>
        public float Reeling { get; private set; }

        /// <summary>Seconds for which he still runs.</summary>
        public float Fear { get; private set; }

        /// <summary>Whether he takes up a stick when he hits back: a constable always, of the others one in two.</summary>
        public static bool TakesAStick(bool police, int voice) => police || voice % 2 == 0;

        /// <summary>Whether he hits back rather than runs: constables, and two in five of the younger men.</summary>
        public static bool IsBrave(bool child, bool police, bool woman, bool old, int voice)
        {
            if (child)
            {
                return false;
            }

            return police || (!woman && !old && (voice * 7 + 3) % 5 < 2);
        }

        /// <summary>
        /// He is cut by a blade, by where it met him and how fast it went. Wounds add up; one in the leg brings him down, and one that takes the head
        /// is the last.
        /// </summary>
        public Harm Cut(BodyPart part, float speed, bool beheads, bool brave)
        {
            if (_child || Dead)
            {
                return Harm.None;
            }

            _wounds += Strike.ByABlade(part, speed, _police);
            if (beheads || _wounds >= Strike.Bears)
            {
                return Die();
            }

            if (part == BodyPart.Leg)
            {
                Goes = Goes.Limps;
            }

            if (part == BodyPart.Arm && Goes == Goes.Well)
            {
                Goes = Goes.HoldsHisArm;
            }

            if (part == BodyPart.Leg && !Down)
            {
                return Fall();
            }

            Reel(brave ? 0f : 14f);
            return Harm.Reels;
        }

        /// <summary>He is hit with a fist or a stick. Enough of it knocks him down, and the head bears less.</summary>
        public Harm Beat(BodyPart part, float force, bool brave)
        {
            if (_child || Dead || Down)
            {
                return Harm.None;
            }

            _hurt += force * Strike.ByAFist(part);
            if (_hurt >= FallsAt)
            {
                return Fall();
            }

            Reel(brave ? 0f : 12f);
            return Harm.Reels;
        }

        /// <summary>
        /// A vehicle meets him, at so many metres a second straight at him: one that grazes him counts little. Slowly it only pushes him aside; and
        /// the higher it reaches up him, the less it takes to kill.
        /// </summary>
        public Harm RunInto(float speed, BodyPart highest)
        {
            if (Dead || Down)
            {
                return Harm.None;
            }

            if (_child || speed < OnlyPushesBelow)
            {
                return Harm.StepsAside;
            }

            if (speed >= Strike.AVehicleKillsFrom(highest))
            {
                return Die();
            }

            Goes = Goes.Limps;
            return Fall();
        }

        /// <summary>He has seen something terrible and runs. A constable does not, nor one who is in a fight.</summary>
        public bool Frighten(bool fights)
        {
            if (Dead || Down || fights || _police)
            {
                return false;
            }

            Fear = Math.Max(Fear, 10f + _voice % 5);
            return true;
        }

        /// <summary>He runs for so many seconds more; true when he has had enough of it now.</summary>
        public bool CalmsDown(float seconds)
        {
            Fear -= seconds;
            return Fear <= 0f;
        }

        /// <summary>He staggers for so many seconds more; true when he has his feet under him again now.</summary>
        public bool Steadies(float seconds)
        {
            Reeling -= seconds;
            return Reeling <= 0f;
        }

        /// <summary>How he was seen to take it holds him for so long (ShownHarm.Holds).</summary>
        public void HeldFor(float seconds) => Reeling = seconds;

        /// <summary>Lies there, gets up again, and has had enough.</summary>
        /// <param name="risesIn">So long he takes to get up.</param>
        public Rising Lie(float seconds, float risesIn)
        {
            if (_downFor > 0f)
            {
                _downFor -= seconds;
                if (_downFor > 0f)
                {
                    return Rising.Lies;
                }

                _rising = risesIn;
                return Rising.GetsUp;
            }

            _rising -= seconds;
            if (_rising > 0f)
            {
                return Rising.IsRising;
            }

            _rising = 0f;
            Fear = _police ? 0f : 9f;
            return Rising.Stands;
        }

        Harm Fall()
        {
            _hurt = 0f;
            _downFor = 11f + _voice % 5;
            return Harm.Falls;
        }

        Harm Die()
        {
            Dead = true;
            return Harm.Dies;
        }

        void Reel(float fear)
        {
            Reeling = ShownHarm.Holds(Taken.HitChest);
            Fear = Math.Max(Fear, fear);
        }
    }
}
