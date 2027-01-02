namespace OpenWorld.Rules.Water
{
    /// <summary>
    /// Which movement a person in deep water makes: he treads water while he stays where he is, swims a breast stroke along the
    /// surface, and swims with his whole body under once his head is under. The names are the names of his clips.
    /// </summary>
    public static class Strokes
    {
        /// <summary>Staying where he is, upright, head out.</summary>
        public const string Tread = "Tread";

        /// <summary>Along the surface.</summary>
        public const string Swim = "Swim";

        /// <summary>Along under the water.</summary>
        public const string SwimUnder = "SwimUnder";

        /// <summary>Slower than this over the ground under the water, in metres a second, he is staying where he is.</summary>
        public const float SwimsAbove = 0.3f;

        const float HalfUpright = 0.5f;

        /// <summary>The movement for a swimmer going this fast along, with his head under the water or out of it.</summary>
        /// <param name="upright">How upright he is because the bed is near (<see cref="Footing"/>).</param>
        public static string Now(float metresPerSecondAlong, bool headUnder, float upright = 0f)
        {
            if (metresPerSecondAlong <= SwimsAbove || upright > HalfUpright)
            {
                return Tread;
            }

            return headUnder ? SwimUnder : Swim;
        }
    }
}
