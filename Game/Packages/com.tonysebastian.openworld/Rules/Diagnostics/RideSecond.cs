namespace OpenWorld.Rules.Diagnostics
{
    /// <summary>One second of a recorded ride: where he was, what he did, and what the pictures of that second cost.</summary>
    public readonly struct RideSecond
    {
        public RideSecond(float at, RideScene scene, int frames, float worst, PictureCost cost, float garbage, string without = null)
        {
            At = at;
            Scene = scene;
            Frames = frames;
            Worst = worst;
            Cost = cost;
            Garbage = garbage;
            Without = without;
        }

        /// <summary>Seconds since the recording began; time in a menu does not count.</summary>
        public float At { get; }

        public RideScene Scene { get; }

        /// <summary>Pictures drawn in it.</summary>
        public int Frames { get; }

        /// <summary>The longest picture, in milliseconds: a hitch shows here.</summary>
        public float Worst { get; }

        public PictureCost Cost { get; }

        /// <summary>Memory thrown away for each picture, in KB.</summary>
        public float Garbage { get; }

        /// <summary>The part left out to see what it costs; empty for the second in which it is put back; null when nothing is tried.</summary>
        public string Without { get; }

        /// <summary>Seen as the game really is: nothing left out, nothing being put back.</summary>
        public bool AsItIs => Without == null;
    }

    /// <summary>Where he was in that second and what he did.</summary>
    public readonly struct RideScene
    {
        public RideScene(string place, int x, int z, string doing, float speed, string level, string sky, bool loading)
        {
            Place = place;
            X = x;
            Z = z;
            Doing = doing;
            Speed = speed;
            Level = level;
            Sky = sky;
            Loading = loading;
        }

        public string Place { get; }
        public int X { get; }
        public int Z { get; }
        public string Doing { get; }

        /// <summary>In km/h.</summary>
        public float Speed { get; }
        public string Level { get; }

        /// <summary>The hour and the weather.</summary>
        public string Sky { get; }

        /// <summary>The ground round him was still coming.</summary>
        public bool Loading { get; }

        /// <summary>In one word, what he does: the vehicle's name at the wheel; on foot the movement, and when he only walks, how fast.</summary>
        public static string Word(string vehicle, string movement, bool running, float speed)
        {
            if (vehicle != null)
            {
                return "drives " + vehicle;
            }

            if (movement != "Walking")
            {
                return movement.ToLowerInvariant();
            }

            if (speed < 0.5f)
            {
                return "stands";
            }

            return running ? "runs" : "walks";
        }
    }
}
