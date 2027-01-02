namespace OpenWorld.Rules.People
{
    /// <summary>
    /// Sitting on a bench. People are of different sizes (1 is the middle size) and the sitting pose grows with them: sat with their
    /// feet on the floor whatever their size, the tall float over the seat and the short sink into it. A person is sat by the underside
    /// of his pelvis, which rests on the seat; where his feet then are follows from his size.
    /// </summary>
    public static class Sitting
    {
        /// <summary>How high the hip bone is over the feet in the sitting pose, as a share of his size (measured on four sitters).</summary>
        public const float HipsOverFeet = 0.572f;

        /// <summary>How far the underside of the pelvis is below the hip bone, as a share of his size.</summary>
        public const float UndersideUnderHips = 0.168f;

        /// <summary>How high his hip bone is over the seat when he sits on it, in metres.</summary>
        public static float HipsOverSeat(float size)
        {
            return UndersideUnderHips * size;
        }

        /// <summary>How far under the top of the seat his feet belong, in metres.</summary>
        public static float FeetUnderSeat(float size)
        {
            return (HipsOverFeet - UndersideUnderHips) * size;
        }
    }
}
