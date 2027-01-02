using System;
using System.Numerics;

namespace OpenWorld.Rules.Combat
{
    /// <summary>
    /// Every link back to its length at once: a chain of rods is a band matrix with one row a link, solved from end to end. No rubber,
    /// however fast it is swung. The first two nodes are the hand's and do not give.
    /// </summary>
    sealed class LinkedRods
    {
        const int First = 1;
        const int Rounds = 8;
        const float GoodEnough = 0.0004f;
        const float Exact = 0.0002f;

        readonly int _last;
        readonly float _link;
        readonly Vector3[] _way;
        readonly float[] _c;
        readonly float[] _d;

        public LinkedRods(int nodes, float link)
        {
            _last = nodes - 2;
            _link = link;
            _way = new Vector3[nodes];
            _c = new float[nodes];
            _d = new float[nodes];
        }

        public void KeepLength(Vector3[] at)
        {
            for (int round = 0; round < Rounds; round++)
            {
                float worst = Measure(at);
                if (worst >= Exact)
                {
                    Solve(at);
                }

                if (worst <= GoodEnough)
                {
                    return;
                }
            }
        }

        // The way of every link, and how far the worst is from its length. Link k joins node k and k + 1.
        float Measure(Vector3[] at)
        {
            float worst = 0f;
            for (int k = First; k <= _last; k++)
            {
                Vector3 d = at[k + 1] - at[k];
                float length = d.Length();
                _way[k] = length > 1e-6f ? d / length : -Vector3.UnitY;
                worst = MathF.Max(worst, MathF.Abs(length - _link));
            }

            return worst;
        }

        void Solve(Vector3[] at)
        {
            for (int k = First; k <= _last; k++)
            {
                Row(k, Vector3.Dot(at[k + 1] - at[k], _way[k]) - _link);
            }

            for (int k = _last - 1; k >= First; k--)
            {
                _d[k] -= _c[k] * _d[k + 1];
            }

            for (int k = First; k <= _last; k++)
            {
                Vector3 move = _way[k] * _d[k];
                if (k > First)
                {
                    at[k] += move;
                }

                at[k + 1] -= move;
            }
        }

        void Row(int k, float over)
        {
            float free = k > First ? 1f : 0f;
            float before = k > First ? -Vector3.Dot(_way[k - 1], _way[k]) : 0f;
            float after = k < _last ? -Vector3.Dot(_way[k], _way[k + 1]) : 0f;
            float main = free + 1f - before * _c[k - 1];
            _c[k] = after / main;
            _d[k] = (over - before * _d[k - 1]) / main;
        }
    }
}
