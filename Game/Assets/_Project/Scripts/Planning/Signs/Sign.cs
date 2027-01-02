using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Planning
{
    /// <summary>Which way a place lies.</summary>
    public enum Turn
    {
        Ahead,
        Left,
        Right,
    }

    /// <summary>A line of a sign: a place, its way and how far.</summary>
    public struct Row
    {
        public Turn Turn;
        public string Name;
        public float Metres;
    }

    /// <summary>A direction sign before a junction.</summary>
    public sealed class Sign
    {
        public Vector2 At { get; set; }
        public Vector2 Way { get; set; }
        public float HalfRoad { get; set; }
        public List<Row> Rows { get; set; } = new List<Row>();
    }
}
