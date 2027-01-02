using System.Numerics;

namespace OpenWorld.Rules.Water
{
    /// <summary>What a swimmer is asking for and where he is, for one step of time. Plain numbers, filled in by whoever reads the keys and the water.</summary>
    public struct SwimStroke
    {
        /// <summary>Where he wants to go, in the world; its length is how hard he asks, up to 1.</summary>
        public Vector3 Way;

        /// <summary>The way his body faces.</summary>
        public Vector3 Facing;

        /// <summary>The upward part of where he looks, from -1 (straight down) to 1 (straight up).</summary>
        public float LookUp;

        /// <summary>He swims hard.</summary>
        public bool Fast;

        /// <summary>He holds the key that takes him down.</summary>
        public bool Dive;

        /// <summary>He holds the key that takes him up.</summary>
        public bool Rise;

        /// <summary>How deep he is, in metres from his soles to the surface; 0 or less when he is out of the water.</summary>
        public float Depth;

        /// <summary>How upright he is because the bed is near (<see cref="Footing"/>), 0 to 1.</summary>
        public float Upright;

        /// <summary>How the water itself moves here.</summary>
        public Vector3 Current;

        /// <summary>How fast things fall, for the moments a leap or a wave has him in the air.</summary>
        public float Gravity;
    }
}
