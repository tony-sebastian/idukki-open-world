using System;
using System.Collections.Generic;
using System.Numerics;

namespace OpenWorld.Rules.World
{
    /// <summary>
    /// The posts of the electricity board: where on each a wire lies, how far apart they stand, how a wire hangs. The places are those of the models
    /// (Tools/threejs/models/electric_post.js, its .json): x to the side on which the low wires are, y up, z along the line.
    /// </summary>
    public static class ElectricPost
    {
        /// <summary>Places along a road are counted in these, in metres, from its beginning: so two squares of the world agree on them.</summary>
        public const float Slot = 16f;

        /// <summary>In a village every so many of them there is a post: 32 metres.</summary>
        public const int SlotsInAVillage = 2;

        /// <summary>And between villages: 48 metres.</summary>
        public const int SlotsOutside = 3;

        /// <summary>No wire is strung further than this, over a river at the most.</summary>
        public const float Furthest = 95f;

        /// <summary>A house hangs on the nearest post not further off than this.</summary>
        public const float ToAHouse = 38f;

        const float LowSide = 0.186f;
        const float LowStep = 0.3f;

        /// <summary>The three wires of 11,000 volts.</summary>
        public static readonly Vector3[] High =
        {
            new Vector3(-0.53f, 7.645f, 0.096f),
            new Vector3(0f, 7.925f, 0.092f),
            new Vector3(0.53f, 7.645f, 0.096f),
        };

        /// <summary>Where they arrive at a transformer.</summary>
        public static readonly Vector3[] AtTheTransformer =
        {
            new Vector3(-0.9f, 7.505f, 0.1f),
            new Vector3(0f, 7.505f, 0.1f),
            new Vector3(0.9f, 7.505f, 0.1f),
        };

        /// <summary>The low wires, from above: three phases, that of the street lamps, and the neutral one.</summary>
        public const int LowWires = 5;

        /// <summary>The place of a low wire.</summary>
        /// <param name="high">On a post that carries 11,000 volts as well they hang lower.</param>
        public static Vector3 Low(bool high, int wire) =>
            new Vector3(high ? LowSide : LowSide - 0.01f, (high ? 5.6f : 6.25f) - wire * LowStep, 0f);

        /// <summary>How deep a wire hangs in the middle, in metres: a hundredth and a half of the way, more where it is long.</summary>
        public static float Sag(float span) => span * 0.012f + span * span * 0.00009f;

        /// <summary>A place on a hanging wire, 0 at one end and 1 at the other.</summary>
        public static Vector3 Hangs(Vector3 from, Vector3 to, float share)
        {
            float span = Vector2.Distance(new Vector2(from.X, from.Z), new Vector2(to.X, to.Z));
            Vector3 straight = Vector3.Lerp(from, to, share);
            return straight - Vector3.UnitY * (Sag(span) * 4f * share * (1f - share));
        }

        /// <summary>The slots of a piece of road at which posts are wanted.</summary>
        /// <param name="from">Metres of the road before the piece.</param>
        /// <param name="to">And at its end.</param>
        /// <param name="inAVillage">Whether a place, in metres of the road, lies in one.</param>
        public static IEnumerable<int> Slots(float from, float to, Func<float, bool> inAVillage)
        {
            for (int slot = (int)Math.Ceiling(from / Slot); slot * Slot <= to; slot++)
            {
                bool inside = inAVillage(slot * Slot);
                bool changes = inAVillage((slot - 1) * Slot) != inside || inAVillage((slot - 2) * Slot) != inside;
                // where a village begins or ends both ways of counting hold, or the two would leave 64 metres between them
                if (
                    slot % (inside ? SlotsInAVillage : SlotsOutside) == 0
                    || (changes && slot % (inside ? SlotsOutside : SlotsInAVillage) == 0)
                )
                {
                    yield return slot;
                }
            }
        }
    }
}
