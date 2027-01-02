using System;
using OpenWorld.Rules;

namespace Idukki.Rules.Water
{
    /// <summary>What a crocodile is about.</summary>
    public enum CrocodileMood
    {
        Basking,
        Drifting,
        Cruising,
        Stalking,
        Rushing,
        Leaving,
        Walking,
    }

    /// <summary>Where it makes for next. The game looks for such a place and says whether it found one.</summary>
    public enum CrocodileGoal
    {
        /// <summary>It keeps to where it was going.</summary>
        AsBefore,

        /// <summary>Him.</summary>
        Him,

        /// <summary>Somewhere in the water near its home, within <see cref="CrocodileMind.Wanders"/> metres.</summary>
        Anywhere,

        /// <summary>A flat place on the bank, to lie in the sun: <see cref="CrocodileMind.FoundABank"/>.</summary>
        ABank,

        /// <summary>From the bank into water it can dive in: <see cref="CrocodileMind.FoundWater"/>.</summary>
        DeepWater,

        /// <summary>Off into open water, away from him.</summary>
        AwayFromHim,
    }

    /// <summary>What it knows of the world in this step.</summary>
    public struct CrocodileSight
    {
        /// <summary>Metres to the player on foot; far more than it sees when there is none.</summary>
        public float Away;

        /// <summary>Metres from its snout to him.</summary>
        public float FromTheSnout;

        /// <summary>He is in the same water, deep enough to be caught in.</summary>
        public bool Prey;

        /// <summary>It is in water deep enough to swim in.</summary>
        public bool Swimming;

        /// <summary>Metres to where it is going.</summary>
        public float ToTheGoal;

        /// <summary>A vehicle with its engine running is near.</summary>
        public bool Noise;
    }

    /// <summary>
    /// The mind of a mugger. By day it lies on a bank or drifts with only its eyes and back out of the water; a man in the water brings
    /// it down and after him, slowly and deep, then in one rush; it bites, lets go and circles off before it comes again. On land it only
    /// defends itself. It leaves children and everybody else alone: it goes for the player only.
    /// </summary>
    public sealed class CrocodileMind
    {
        /// <summary>How deep its feet hang while it drifts with its eyes out.</summary>
        public const float EyesOut = 0.245f;

        const float Sees = 30f;
        const float RushFrom = 4.5f;
        const float BiteReaches = 1.35f;
        const float BiteInWater = 34f;
        const float BiteOnLand = 22f;
        const float LeavesInPeaceFor = 7f;

        readonly Random _dice;
        float _until;
        float _sinceBite = 99f;
        bool _splashed;

        public CrocodileMind(CrocodileMood mood, Random dice)
        {
            _dice = dice;
            Turn(mood, Between(10f, 40f));
        }

        public CrocodileMood Now { get; private set; }

        /// <summary>How fast it wants to go, in metres a second, and how much quicker it gets in a second.</summary>
        public float Speed { get; private set; }

        public float Quickens =>
            Speed > 4f ? 9f
            : Now == CrocodileMood.Leaving ? 4.5f
            : 1.4f;

        /// <summary>How fast it turns, in degrees a second.</summary>
        public float Turns { get; private set; }

        /// <summary>How deep it wants to be, and how fast it goes there.</summary>
        public float Depth { get; private set; }

        public float Dives => Now == CrocodileMood.Rushing ? 1.6f : 0.45f;

        /// <summary>How far its mouth is to be open, in degrees.</summary>
        public float Jaw { get; private set; }

        public CrocodileGoal Goal { get; private set; }

        /// <summary>How far round its home it looks for a place to swim to.</summary>
        public float Wanders { get; private set; }

        /// <summary>It turns towards him where it lies.</summary>
        public bool FacesHim { get; private set; }

        /// <summary>It breaks the surface in this step.</summary>
        public bool Splashes { get; private set; }

        /// <summary>What a bite in this step costs him; 0 when it does not bite.</summary>
        public float Bite { get; private set; }

        /// <summary>It has only just bitten: its mouth is shut on it.</summary>
        public bool Holds => _sinceBite < 0.5f;

        public void FoundABank(bool found) => Turn(found ? CrocodileMood.Walking : CrocodileMood.Drifting, Between(20f, 60f));

        public void FoundWater(bool found) => Turn(found ? CrocodileMood.Walking : CrocodileMood.Leaving, found ? 8f : 6f);

        public void Step(CrocodileSight sight, float yawn, float seconds)
        {
            _until -= seconds;
            _sinceBite += seconds;
            Goal = CrocodileGoal.AsBefore;
            FacesHim = false;
            Splashes = false;
            Bite = 0f;
            Jaw = 0f;
            Moves(0f, 40f, EyesOut);
            switch (Now)
            {
                case CrocodileMood.Basking:
                    Bask(sight, yawn);
                    break;
                case CrocodileMood.Drifting:
                    Drift();
                    break;
                case CrocodileMood.Cruising:
                    Cruise(sight);
                    break;
                case CrocodileMood.Stalking:
                    Stalk(sight);
                    break;
                case CrocodileMood.Rushing:
                    Rush(sight);
                    break;
                case CrocodileMood.Leaving:
                    Moves(2.4f, 90f, 1.6f);
                    if (_until < 0f)
                    {
                        Turn(CrocodileMood.Cruising, 6f);
                    }

                    break;
                case CrocodileMood.Walking:
                    Walk(sight);
                    break;
            }

            bool idle = Now == CrocodileMood.Drifting || Now == CrocodileMood.Cruising;
            if (idle && sight.Prey && sight.Away < Sees && _sinceBite > LeavesInPeaceFor)
            {
                Turn(CrocodileMood.Stalking, 0f);
            }
        }

        // It cools itself with its mouth open; somebody who comes near is shown it, and who comes nearer is bitten. Then it slips away.
        void Bask(CrocodileSight sight, float yawn)
        {
            Jaw = yawn > 0.55f ? 24f : 0f;
            if (sight.Away < 5.5f)
            {
                Jaw = 30f;
                FacesHim = true;
                if (sight.Away < 2.3f && _sinceBite > 1.6f)
                {
                    Bites(BiteOnLand);
                }
            }

            bool hasBitten = sight.Away < 5f && _sinceBite < 1.2f;
            if (hasBitten || sight.Noise || _until < 0f)
            {
                Goal = CrocodileGoal.DeepWater;
            }
        }

        void Drift()
        {
            Moves(0.12f, 12f, EyesOut);
            if (_until >= 0f)
            {
                return;
            }

            Turn(CrocodileMood.Cruising, Between(8f, 20f));
            WanderOff(12f);
        }

        void Cruise(CrocodileSight sight)
        {
            Moves(0.7f, 40f, EyesOut);
            if (sight.ToTheGoal < 1.5f)
            {
                WanderOff(16f);
            }

            if (_until >= 0f)
            {
                return;
            }

            if (_dice.NextDouble() < 0.3)
            {
                Goal = CrocodileGoal.ABank;
            }
            else
            {
                Turn(CrocodileMood.Drifting, Between(20f, 60f));
            }
        }

        void Stalk(CrocodileSight sight)
        {
            Goal = CrocodileGoal.Him;
            Moves(1.5f, 65f, Maths.Lerp(0.5f, 1.5f, Maths.InverseLerp(5f, 12f, sight.Away)));
            if (!sight.Prey || sight.Away > Sees * 1.4f)
            {
                Turn(CrocodileMood.Cruising, 12f);
                return;
            }

            if (sight.Away >= RushFrom)
            {
                return;
            }

            Turn(CrocodileMood.Rushing, 2.4f);
            _splashed = false;
        }

        void Rush(CrocodileSight sight)
        {
            Goal = CrocodileGoal.Him;
            Moves(5.2f, 150f, 0.32f);
            Jaw = sight.Away < 3.2f ? 38f : 0f;
            Splashes = !_splashed && sight.Away < 3f;
            _splashed |= Splashes;
            bool reaches = sight.FromTheSnout < BiteReaches && _sinceBite > 2f;
            if (reaches)
            {
                Bites(BiteInWater);
            }

            if (!reaches && _until >= 0f && sight.Prey)
            {
                return;
            }

            Turn(CrocodileMood.Leaving, 5f);
            Goal = CrocodileGoal.AwayFromHim;
        }

        void Walk(CrocodileSight sight)
        {
            Moves(0.55f, 45f, EyesOut);
            bool there = sight.ToTheGoal < 0.6f || _until < 0f;
            if (!sight.Swimming && there)
            {
                Turn(CrocodileMood.Basking, Between(60f, 240f));
            }
            else if (_until < -30f)
            {
                Turn(CrocodileMood.Cruising, 0f);
            }
        }

        void Moves(float speed, float turns, float depth)
        {
            Speed = speed;
            Turns = turns;
            Depth = depth;
        }

        void Turn(CrocodileMood mood, float seconds)
        {
            Now = mood;
            _until = seconds;
        }

        void WanderOff(float metres)
        {
            Wanders = metres;
            Goal = CrocodileGoal.Anywhere;
        }

        void Bites(float harm)
        {
            Bite = harm;
            _sinceBite = 0f;
        }

        float Between(float least, float most) => Maths.Lerp(least, most, (float)_dice.NextDouble());
    }
}
