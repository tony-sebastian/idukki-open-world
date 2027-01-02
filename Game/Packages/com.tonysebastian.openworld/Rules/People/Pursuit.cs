using System;

namespace OpenWorld.Rules.People
{
    /// <summary>
    /// How the police look for him. Hurting people is told if somebody sees it or the victim lives to tell; a little later they know, and a
    /// patrol sets out. Out of their sight long enough, they give up. Caught, he pays a fine and is let go.
    /// Three levels: a fight, a stabbing or somebody run over, somebody killed.
    /// </summary>
    public sealed class Pursuit
    {
        /// <summary>Somebody this near to it hears it, in metres.</summary>
        public const float Hears = 45f;

        /// <summary>How far they see him.</summary>
        public const float Sees = 70f;

        /// <summary>One of them this near has hold of him.</summary>
        public const float Holds = 1.7f;

        /// <summary>Knocked out, he is theirs if one of them is this near.</summary>
        public const float PicksHimUp = 12f;

        /// <summary>Seconds between two looks for him.</summary>
        public const float LooksEvery = 0.25f;

        /// <summary>A patrol sets out no nearer to him than this, and no further than <see cref="SetsOutWithin"/>.</summary>
        public const float SetsOutBeyond = 90f;

        public const float SetsOutWithin = 230f;

        const int Highest = 3;
        const float HoldFor = 2.6f;
        const float BetweenPatrols = 7f;
        const float OnTheirWay = 0.25f;
        const float LeftBehind = 150f;

        static readonly float[] TellAfter = { 0f, 6f, 4f, 3f };
        static readonly float[] ComeAfter = { 0f, 14f, 9f, 6f };
        static readonly float[] GiveUpAfter = { 0f, 40f, 60f, 85f };
        static readonly int[] Fines = { 0, 2000, 10000, 40000 };

        float _unseen;
        float _next;
        float _told;
        float _held;
        int _telling;
        bool _met;

        /// <summary>0: nobody is looking for him; 1 to 3 otherwise.</summary>
        public int Level { get; private set; }

        /// <summary>How near they are to giving up, 0 to 1.</summary>
        public float Forgotten => Level == 0 ? 0f : Maths.Clamp(_unseen / GiveUpAfter[Level], 0f, 1f);

        /// <summary>How many get down from a jeep.</summary>
        public int InAJeep => Level == Highest ? 3 : 2;

        /// <summary>What a blow weighs; an officer struck weighs more.</summary>
        public static int ForABlow(bool officer) => officer ? 2 : 1;

        /// <summary>What a wound weighs, by blade or by wheel.</summary>
        public static int ForAWound(bool died) => died ? Highest : 2;

        /// <summary>Whether it gets about at all: the victim lives to tell it, was an officer, or somebody was near.</summary>
        public static bool GetsAbout(bool victimDied, bool officer, bool somebodyNear) => !victimDied || officer || somebodyNear;

        /// <summary>
        /// Whether the constables leave their jeep: near him, when he is on foot or has all but stopped, and they have too;
        /// or a little further off where they cannot get on by road.
        /// </summary>
        public static bool GetDown(float metresAway, bool heDrives, float hisSpeed, float theirSpeed, float stuckFor)
        {
            bool caughtUp = metresAway < 26f && (!heDrives || hisSpeed < 12f) && theirSpeed < 14f;
            return caughtUp || (metresAway < 70f && stuckFor > 6f);
        }

        /// <summary>Whether a patrol has lost him: far off, or stuck where it is of no use. Another is sent for it.</summary>
        public static bool PatrolLost(float metresAway, float stuckFor)
        {
            return metresAway > 420f || (metresAway > 90f && stuckFor > 12f);
        }

        /// <summary>Whether a man on foot, or an empty jeep, is left behind for good.</summary>
        public static bool IsLeftBehind(float metresAway) => metresAway > LeftBehind;

        /// <summary>Somebody goes to tell them. While they look for him already, a new thing of the same weight only keeps them at it.</summary>
        public void Report(int level, bool getsAbout)
        {
            if (Level > 0 && Level >= level)
            {
                _unseen = 0f;
                return;
            }

            if (!getsAbout || level <= _telling)
            {
                return;
            }

            if (_telling == 0)
            {
                _told = TellAfter[level];
            }

            _telling = level;
        }

        /// <summary>They look for him now.</summary>
        public void Want(int level)
        {
            if (level <= Level)
            {
                return;
            }

            level = Math.Min(Highest, level);
            if (Level == 0)
            {
                _next = ComeAfter[level];
            }

            Level = level;
            _unseen = 0f;
        }

        /// <summary>They stop looking.</summary>
        public void CallOff()
        {
            Level = 0;
            _met = false;
            _telling = 0;
            _unseen = 0f;
            _held = 0f;
        }

        /// <summary>Time goes on for whoever is on the way to tell them. Says whether they look for him.</summary>
        public bool Hear(float seconds)
        {
            if (_telling > 0)
            {
                _told -= seconds;
                if (_told <= 0f)
                {
                    Want(_telling);
                    _telling = 0;
                }
            }

            return Level > 0;
        }

        /// <summary>
        /// Time goes on for their search, and it says whether they have had enough of it. Until they have come and seen him they are
        /// only on their way, and it counts for less.
        /// </summary>
        public bool GivesUp(bool inSight, float seconds)
        {
            _met |= inSight;
            _unseen = inSight ? 0f : _unseen + seconds * (_met ? 1f : OnTheirWay);
            return _unseen > GiveUpAfter[Level];
        }

        /// <summary>Whether another patrol sets out now, with so many jeeps under way and so many constables on foot.</summary>
        public bool SendsAnother(int jeeps, int onFoot, float seconds)
        {
            _next -= seconds;
            if (_next > 0f)
            {
                return false;
            }

            _next = BetweenPatrols;
            int there = jeeps + (onFoot + 1) / 2;
            return there < (Level == 1 ? 1 : 2);
        }

        /// <summary>Whether he is theirs: knocked out near them, or standing still with one of them holding him for a while.</summary>
        public bool IsTaken(bool held, bool standsStill, bool knockedOutNearThem, float seconds)
        {
            _held = held && standsStill ? _held + seconds : 0f;
            return knockedOutNearThem || _held > HoldFor;
        }

        /// <summary>The fine: never more than he has.</summary>
        public int Fine(int money) => Math.Min(money, Fines[Level]);
    }
}
