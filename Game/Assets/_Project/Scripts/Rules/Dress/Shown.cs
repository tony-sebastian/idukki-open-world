using System;

namespace Idukki.Rules.Dress
{
    /// <summary>
    /// How his body lies under what he wears: cloth presses in what is under it, a little, so that no skin comes through when he
    /// moves (docs/PROBLEMS.md, P-0031). One shape of his body for each way he can be dressed; in his boxer alone it is as it is.
    /// </summary>
    public enum UnderCloth
    {
        /// <summary>His boxer alone.</summary>
        Nothing,

        /// <summary>The mundu let down, the shirt's tail over it.</summary>
        MunduAndShirt,

        /// <summary>The shirt tucked in under the mundu folded up.</summary>
        ShirtAndMunduUp,

        /// <summary>The mundu let down, no shirt.</summary>
        Mundu,

        /// <summary>The mundu folded up, no shirt.</summary>
        MunduUp,

        /// <summary>The shirt over his boxer.</summary>
        Shirt,

        /// <summary>On a seat in a mundu and a shirt. Only a skin to draw, never a shape to press him into.</summary>
        SeatedInShirtAndMundu,

        /// <summary>On a seat in a mundu alone. The same.</summary>
        SeatedInMundu,
    }

    /// <summary>
    /// Which clothes of a man are drawn, and how his body lies under them. His body is whole and always drawn, in its boxer.
    /// </summary>
    public readonly struct Shown : IEquatable<Shown>
    {
        /// <summary>The mundu folded up over his skin.</summary>
        public readonly bool MunduUp;

        /// <summary>The mundu folded up over his shirt's tail.</summary>
        public readonly bool MunduUpOverShirt;

        /// <summary>The mundu folded up as it lies while he sits: its lifted front on top of his lap.</summary>
        public readonly bool MunduUpSitting;

        /// <summary>The mundu as tank and seat of a motorcycle have pushed it up, across his thighs.</summary>
        public readonly bool MunduAstride;

        /// <summary>The mundu let down to the ankle, as it lies under a shirt: its top is not seen and is not there.</summary>
        public readonly bool MunduDown;

        /// <summary>The mundu let down to the ankle, whole, tied at the waist: as it is seen when he wears no shirt.</summary>
        public readonly bool MunduDownBare;

        /// <summary>The mundu on its way up or down in his hands: the cloth that moves is drawn, and no other mundu.</summary>
        public readonly bool MunduMoving;

        /// <summary>The shirt as it hangs outside.</summary>
        public readonly bool ShirtOut;

        /// <summary>The shirt outside as it lies while he sits: its tail on top of the mundu on his lap. Over his boxer alone it hangs as it is.</summary>
        public readonly bool ShirtOutSitting;

        /// <summary>The shirt with its tail held to him by the fold. It is never tucked in: from the skin outwards lie the mundu's first part, the shirt, and
        /// over the shirt only what is folded up (the owner's rule, 2026-12-31).</summary>
        public readonly bool ShirtTucked;

        /// <summary>The shape of his body and his boxer under these clothes.</summary>
        public readonly UnderCloth Under;

        /// <summary>
        /// Skin that lies under cloth is left out, so that it cannot come through (P-0070). Not while his hands move the mundu, and not on a seat: there
        /// more of him is seen than as he stands and walks.
        /// </summary>
        public readonly bool CoveredSkinLeftOut;

        /// <summary>
        /// Which skin is drawn: that without what nobody can see now (the owner, 2027-01-02: "drawing should be conditional"). What is not drawn cannot come
        /// through the cloth over it (P-0124), so everything is left out that what he does and the height of the eye do not show.
        /// </summary>
        public readonly UnderCloth Skin;

        /// <summary>His boxer is not drawn. It is only where one can look in under a mundu folded or moving (from below, and while he swims, climbs or rolls),
        /// and without one.</summary>
        public readonly bool BoxerLeftOut;

        /// <summary>
        /// The lifted edge comes to lie over the shirt's tail when so much of the folding is done. What hangs from his waist stays under the shirt.
        /// </summary>
        const float TailGoesUnder = 0.36f;

        /// <summary>The tail comes out again when so much of the letting down is done.</summary>
        const float TailComesOut = 0.45f;

        /// <summary>Whether the same is drawn. Asked for every man in every picture: without this it is done by looking the fields up by name, which throws
        /// memory away each time.</summary>
        public bool Equals(Shown other)
        {
            bool mundu =
                MunduUp == other.MunduUp
                && MunduUpOverShirt == other.MunduUpOverShirt
                && MunduUpSitting == other.MunduUpSitting
                && MunduAstride == other.MunduAstride;
            bool down = MunduDown == other.MunduDown && MunduDownBare == other.MunduDownBare && MunduMoving == other.MunduMoving;
            bool shirt = ShirtOut == other.ShirtOut && ShirtOutSitting == other.ShirtOutSitting && ShirtTucked == other.ShirtTucked;
            bool skin =
                Under == other.Under
                && Skin == other.Skin
                && CoveredSkinLeftOut == other.CoveredSkinLeftOut
                && BoxerLeftOut == other.BoxerLeftOut;
            return mundu && down && shirt && skin;
        }

        public override bool Equals(object obj)
        {
            return obj is Shown shown && Equals(shown);
        }

        public static bool operator ==(Shown one, Shown other) => one.Equals(other);

        public static bool operator !=(Shown one, Shown other) => !one.Equals(other);

        public override int GetHashCode()
        {
            return HashCode.Combine(MunduUp, MunduUpOverShirt, MunduDown, MunduDownBare, MunduMoving, ShirtOut, ShirtTucked, (int)Under);
        }

        public Shown(
            bool mundu,
            bool folded,
            bool shirt,
            bool sitting,
            Folding movement = null,
            bool astride = false,
            bool lookedUnder = false
        )
        {
            MunduMoving = mundu && !sitting && movement != null && movement.Going;
            CoveredSkinLeftOut = !MunduMoving && !sitting && !(mundu && folded && lookedUnder);
            BoxerLeftOut = mundu && (sitting || CoveredSkinLeftOut || (MunduMoving && !lookedUnder));
            if (MunduMoving)
            {
                bool under = movement.Up ? movement.Part >= TailGoesUnder : movement.Part < TailComesOut;
                MunduUp = MunduUpOverShirt = MunduUpSitting = MunduAstride = MunduDown = MunduDownBare = ShirtOutSitting = false;
                ShirtOut = shirt && !under;
                ShirtTucked = shirt && under;
                // His legs are seen as he lifts it; his hips are not, and came through the moving cloth; nor his chest, and it came through the shirt (P-0134).
                Skin = lookedUnder ? Beneath(false, false, shirt) : Seated(shirt);
                Under = Beneath(under, !under, shirt); // pressed in as for the mundu it is becoming: his boxer must not show through the moving cloth
                return;
            }

            bool up = mundu && folded;
            bool down = mundu && !folded;
            MunduUp = up && !shirt && !sitting;
            MunduUpOverShirt = up && shirt && !sitting;
            MunduUpSitting = up && sitting && !astride;
            MunduAstride = up && sitting && astride;
            MunduDown = down && shirt;
            MunduDownBare = down && !shirt;
            ShirtOut = shirt && !up && !(down && sitting);
            ShirtOutSitting = shirt && down && sitting;
            ShirtTucked = shirt && up;
            Under = Beneath(up, down, shirt);
            Skin =
                sitting && mundu ? Seated(shirt)
                : CoveredSkinLeftOut ? Under
                : Beneath(false, false, shirt); // his legs whole; what his shirt covers never
        }

        static UnderCloth Seated(bool shirt) => shirt ? UnderCloth.SeatedInShirtAndMundu : UnderCloth.SeatedInMundu;

        static UnderCloth Beneath(bool up, bool down, bool shirt)
        {
            if (up)
            {
                return shirt ? UnderCloth.ShirtAndMunduUp : UnderCloth.MunduUp;
            }

            if (down)
            {
                return shirt ? UnderCloth.MunduAndShirt : UnderCloth.Mundu;
            }

            return shirt ? UnderCloth.Shirt : UnderCloth.Nothing;
        }
    }
}
