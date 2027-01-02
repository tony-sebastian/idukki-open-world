using System.Numerics;

namespace OpenWorld.Rules.World
{
    /// <summary>The kinds of lamp that hang in a shop.</summary>
    public enum LampKind
    {
        /// <summary>The old one of glass with a glowing wire, yellow.</summary>
        Bulb,

        /// <summary>A CFL: a glass hose wound round, a cold white.</summary>
        Spiral,

        /// <summary>A tube light of four feet, a little blue.</summary>
        Tube,

        /// <summary>A white LED bulb.</summary>
        Led,
    }

    /// <summary>
    /// Which lamp a shop has and how it shines (the owner, 2027-01-01: "some cities can have old bulbs; a little more modern city can have this LED bulbs").
    /// </summary>
    public static class ShopLamp
    {
        // Of a hundred shops: old bulbs, CFLs and tubes; the rest have LEDs.
        static readonly (int Bulb, int Spiral, int Tube) Village = (40, 25, 20);
        static readonly (int Bulb, int Spiral, int Tube) Town = (8, 20, 32);

        /// <summary>The lamp of one shop: always the same for the same shop.</summary>
        /// <param name="chance">0 to 99, the shop's own number.</param>
        /// <param name="town">It stands in a row with upper floors, as in the towns.</param>
        public static LampKind Of(int chance, bool town)
        {
            (int bulb, int spiral, int tube) = town ? Town : Village;
            if (chance < bulb)
            {
                return LampKind.Bulb;
            }

            if (chance < bulb + spiral)
            {
                return LampKind.Spiral;
            }

            return chance < bulb + spiral + tube ? LampKind.Tube : LampKind.Led;
        }

        /// <summary>The colour of its light.</summary>
        public static Vector3 Colour(LampKind kind) =>
            kind switch
            {
                LampKind.Bulb => new Vector3(1f, 0.74f, 0.44f),
                LampKind.Spiral => new Vector3(0.93f, 0.97f, 1f),
                LampKind.Tube => new Vector3(0.88f, 0.96f, 1f),
                _ => new Vector3(1f, 0.98f, 0.94f),
            };

        /// <summary>How brightly, against the brightest: an old bulb of 60 W gives a third of what a tube does.</summary>
        public static float Strength(LampKind kind) =>
            kind switch
            {
                LampKind.Bulb => 0.6f,
                LampKind.Spiral => 0.85f,
                _ => 1f,
            };
    }
}
