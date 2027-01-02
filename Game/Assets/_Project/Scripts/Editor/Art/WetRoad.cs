using UnityEngine;

namespace Idukki.Editor.Art
{
    /// <summary>What the rain does to a road (shader OpenWorld/Road).</summary>
    public sealed class WetRoad
    {
        /// <summary>Tar: black when wet, clear water in the hollows.</summary>
        public static readonly WetRoad Tar = new WetRoad
        {
            Drinks = 0.5f,
            Puddles = 0.45f,
            Water = new Color(0.03f, 0.03f, 0.026f),
            Clouded = 0.35f,
        };

        /// <summary>Red earth: more of it stands under water, and one does not see through it.</summary>
        public static readonly WetRoad Earth = new WetRoad
        {
            Drinks = 0.45f,
            Puddles = 0.85f,
            Water = new Color(0.36f, 0.22f, 0.12f),
            Clouded = 0.85f,
        };

        /// <summary>The earth beside the tar: it slopes, and little water stays on it.</summary>
        public static readonly WetRoad Verge = new WetRoad
        {
            Drinks = 0.45f,
            Puddles = 0.6f,
            Water = new Color(0.33f, 0.20f, 0.11f),
            Clouded = 0.85f,
        };

        /// <summary>How much darker it is wet, 0 to 1.</summary>
        public float Drinks { get; private set; }

        /// <summary>How much of a level stretch stands under water after long rain, 0 to 1.</summary>
        public float Puddles { get; private set; }

        /// <summary>The colour of that water, and how little one sees through it.</summary>
        public Color Water { get; private set; }

        public float Clouded { get; private set; }
    }
}
