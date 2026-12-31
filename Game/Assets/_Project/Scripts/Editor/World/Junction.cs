using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Editor.World
{
    public struct Junction
    {
        public Vector2 P;
        public float H;
        public float Width;
        public List<(int run, int idx)> Nodes;
    }
}
