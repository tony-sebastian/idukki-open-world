using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>A road or waterway resampled at a fixed step, with a height per sample.</summary>
    public sealed class Run
    {
        /// <summary>Metres of the road before this stretch begins, so that its texture runs on from tile to tile.</summary>
        public float Gone { get; set; }
        public Way Way { get; set; }
        public List<Vector2> P { get; set; } = new();
        public List<float> H { get; set; } = new();
        public List<bool> Inside { get; set; } = new();
        public List<bool> IsNode { get; set; } = new();

        /// <summary>Half the width of a waterway's bed at each point (Rivers.Widen); null for a road.</summary>
        public List<float> Bed { get; set; }
        public int Count => P.Count;
    }
}
