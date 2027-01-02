using System;
using OpenWorld.Rules;

namespace Idukki.Rules.Dress
{
    /// <summary>What a man of the village does with his kaili just now.</summary>
    public enum MunduWish
    {
        Nothing,
        FoldUp,
        LetDown,
    }

    /// <summary>
    /// When a man of the village folds his kaili up or lets it down. Now and then one stops on his way, folds it and walks on; he does not go on
    /// folding and letting down. Some, folded up, let it down when the player comes past, out of respect; not all of them, and not every time.
    /// </summary>
    public sealed class MunduHabit
    {
        /// <summary>He does not think of it sooner than this after he came out, or after he last touched it, in seconds.</summary>
        public const float SoonestSeconds = 90f;

        /// <summary>And not later than this.</summary>
        public const float LatestSeconds = 600f;

        /// <summary>How near the player passes before a man lets his kaili down for him, in metres.</summary>
        public const float RespectMetres = 7f;

        /// <summary>One man in so many shows respect that way.</summary>
        public const int RespectfulOneIn = 3;

        readonly Random _chance;
        float _untilHeFolds;
        float _untilRespectAgain;

        /// <summary>His kaili is folded up.</summary>
        public bool Folded { get; private set; }

        /// <summary>He is one of those who let it down for somebody they respect.</summary>
        public bool Respectful { get; }

        /// <param name="man">Which man he is: the same number is always the same man.</param>
        /// <param name="folded">How he goes out.</param>
        public MunduHabit(int man, bool folded)
        {
            _chance = new Random(man);
            Folded = folded;
            Respectful = _chance.Next(RespectfulOneIn) == 0;
            _untilHeFolds = Wait();
        }

        /// <summary>One moment of his day: what he does with it now. What is answered is taken as done.</summary>
        /// <param name="dt">Seconds since the last moment.</param>
        /// <param name="handsFree">He stands or walks, and carries and does nothing.</param>
        /// <param name="metresToPlayer">How far the player is.</param>
        /// <param name="seesPlayer">The player is in front of him.</param>
        public MunduWish Step(float dt, bool handsFree, float metresToPlayer, bool seesPlayer)
        {
            _untilHeFolds -= dt;
            _untilRespectAgain -= dt;
            if (!handsFree)
            {
                return MunduWish.Nothing;
            }

            if (Folded)
            {
                return seesPlayer && metresToPlayer <= RespectMetres ? MeetPlayer() : MunduWish.Nothing;
            }

            if (_untilHeFolds > 0f)
            {
                return MunduWish.Nothing;
            }

            Folded = true;
            return MunduWish.FoldUp;
        }

        MunduWish MeetPlayer()
        {
            if (!Respectful || _untilRespectAgain > 0f)
            {
                return MunduWish.Nothing;
            }

            _untilRespectAgain = LatestSeconds;
            _untilHeFolds = Wait();
            Folded = false;
            return MunduWish.LetDown;
        }

        float Wait()
        {
            return Maths.Lerp(SoonestSeconds, LatestSeconds, (float)_chance.NextDouble());
        }
    }
}
