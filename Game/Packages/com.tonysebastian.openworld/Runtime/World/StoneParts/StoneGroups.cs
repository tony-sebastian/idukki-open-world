using System.Collections.Generic;
using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>The boulders of a square, laid together by the patch of ground they lie on, so that a patch out of sight costs one question and not
    /// hundreds.</summary>
    sealed class StoneGroups
    {
        const float Patch = 64f;

        readonly StoneField.Stone[] _stones;
        readonly Matrix4x4[] _at;
        readonly List<Group> _groups = new List<Group>();

        public StoneGroups(StoneField.Stone[] stones, Matrix4x4 square)
        {
            _stones = stones;
            _at = new Matrix4x4[stones.Length];
            var by = new Dictionary<(int, int), Group>();
            for (int i = 0; i < stones.Length; i++)
            {
                StoneField.Stone s = stones[i];
                _at[i] = square * Matrix4x4.TRS(s.At, s.Turn, s.Size);
                var box = new Bounds(Middle(i), Vector3.one * (Mathf.Max(s.Size.x, s.Size.y, s.Size.z) * 1.4f));
                var key = (Mathf.FloorToInt(box.center.x / Patch), Mathf.FloorToInt(box.center.z / Patch));
                if (!by.TryGetValue(key, out Group g))
                {
                    by[key] = g = new Group { Box = box };
                    _groups.Add(g);
                }

                g.Box.Encapsulate(box);
                g.Stones.Add(i);
            }
        }

        public IReadOnlyList<Group> All => _groups;

        public Matrix4x4 At(int stone) => _at[stone];

        public Vector3 Middle(int stone) => _at[stone].GetColumn(3);

        /// <summary>The boulders he could touch, the nearest first.</summary>
        public void Near(Vector3 him, float within, List<(float d, int stone)> into)
        {
            into.Clear();
            foreach (Group g in _groups)
            {
                if (g.Box.SqrDistance(him) > within * within)
                {
                    continue;
                }

                foreach (int i in g.Stones)
                {
                    float d = (Middle(i) - him).sqrMagnitude;
                    if (_stones[i].Solid && d < within * within)
                    {
                        into.Add((d, i));
                    }
                }
            }

            into.Sort((a, b) => a.d.CompareTo(b.d));
        }

        public sealed class Group
        {
            public List<int> Stones { get; } = new List<int>();
            public Bounds Box { get; set; }
        }
    }
}
