using System;

namespace OpenWorld.Rules.Combat
{
    /// <summary>What a man who fights the player sees of him now.</summary>
    public readonly struct FightSight
    {
        /// <summary>How far off he is, on the level, in metres.</summary>
        public readonly float Far;

        /// <summary>How much higher he stands.</summary>
        public readonly float Higher;

        /// <summary>How far, in degrees, he is from straight ahead.</summary>
        public readonly float Aside;

        /// <summary>He lies on the ground.</summary>
        public readonly bool Down;

        /// <summary>He sits in a vehicle.</summary>
        public readonly bool Riding;

        /// <summary>How many of the others who fight him are nearer to him.</summary>
        public readonly int OthersNearer;

        public FightSight(float far, float higher, float aside, bool down, bool riding, int othersNearer)
        {
            Far = far;
            Higher = higher;
            Aside = aside;
            Down = down;
            Riding = riding;
            OthersNearer = othersNearer;
        }
    }

    /// <summary>What he does in this step.</summary>
    public enum FightMove
    {
        /// <summary>He has had enough and goes his way.</summary>
        GivesUp,

        /// <summary>He goes for him, at the speed <see cref="Brawler.Speed"/>.</summary>
        Goes,

        /// <summary>He stands and faces him.</summary>
        Faces,

        /// <summary>A blow begins: <see cref="Brawler.Clip"/>.</summary>
        Strikes,

        /// <summary>He is in the middle of a blow.</summary>
        Striking,

        /// <summary>The blow is over.</summary>
        Recovers,
    }

    /// <summary>
    /// Somebody who does not put up with it, and goes for the player with his fists or a stick: two at a time while the others wait
    /// round them. He gives up when the player is down, far away or has kept off long enough; a constable does not, the law calls him off.
    /// </summary>
    public sealed class Brawler
    {
        const float Reach = 1.35f;
        const float WaitsAt = 2.6f;
        const float BesideAVehicle = 2.4f;
        const float GivesUpFar = 26f;
        const float LeavesARider = 6f;
        const float GivesUpAfter = 35f;
        const int AtOnce = 2;

        readonly bool _police;
        float _wait;
        float _blow;
        float _hitAt;
        float _long;
        int _count;

        public Brawler(bool police, bool stick, float waits)
        {
            _police = police;
            Stick = stick;
            _wait = waits;
        }

        public bool Stick { get; }

        /// <summary>How fast he goes, in metres a second.</summary>
        public float Speed { get; private set; }

        /// <summary>The movement of the blow that begins.</summary>
        public string Clip { get; private set; }

        /// <summary>True in the one step in which the blow arrives; whether it met him is <see cref="Meets"/>.</summary>
        public bool Arrives { get; private set; }

        public bool Meets { get; private set; }

        /// <summary>What a blow that meets costs him.</summary>
        public float Harm => Stick ? 9f : 7f;

        /// <param name="dice">Between 0 and 1: how long he waits after the blow that may begin now.</param>
        public FightMove Step(FightSight him, float seconds, float dice)
        {
            Speed = 0f;
            Arrives = false;
            Meets = false;
            _long += seconds;
            if (!_police && HasEnough(him))
            {
                return FightMove.GivesUp;
            }

            if (_blow > 0f)
            {
                return Swing(him, seconds);
            }

            bool hisTurn = him.OthersNearer < AtOnce;
            float close =
                him.Riding ? BesideAVehicle
                : hisTurn ? Reach
                : WaitsAt;
            if (him.Far > close)
            {
                float runs = _police ? 5.6f : 4.8f;
                Speed = him.Far > close + 1.5f ? runs : 2.2f;
                return FightMove.Goes;
            }

            _wait -= seconds;
            bool strikes = hisTurn && _wait <= 0f && !him.Down && !him.Riding && him.Aside <= 25f;
            if (!strikes)
            {
                return FightMove.Faces;
            }

            Begin(dice);
            return FightMove.Strikes;
        }

        bool HasEnough(FightSight him)
        {
            return him.Far > GivesUpFar || _long > GivesUpAfter || him.Down || (him.Riding && him.Far > LeavesARider);
        }

        FightMove Swing(FightSight him, float seconds)
        {
            bool before = _hitAt > 0f;
            _blow -= seconds;
            _hitAt -= seconds;
            Arrives = before && _hitAt <= 0f;
            float reaches = Reach + (Stick ? 0.65f : 0.35f);
            Meets = Arrives && !him.Riding && !him.Down && him.Far < reaches && Math.Abs(him.Higher) < 1.2f && him.Aside < 55f;
            return _blow <= 0f ? FightMove.Recovers : FightMove.Striking;
        }

        void Begin(float dice)
        {
            int nth = _count++;
            if (Stick)
            {
                Clip = nth % 2 == 0 ? "SlashA" : "SlashB";
            }
            else
            {
                Clip = nth % 3 == 2 ? "Punch" : "Jab";
            }

            _blow = Stick ? 0.62f : 0.80f;
            _hitAt =
                Stick ? 0.22f
                : Clip == "Punch" ? 0.42f
                : 0.30f;
            _wait = Maths.Lerp(0.8f, 1.7f, dice);
        }
    }
}
