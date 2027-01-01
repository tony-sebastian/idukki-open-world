using System.Collections.Generic;

namespace Idukki.Rules.Home
{
    /// <summary>
    /// Where he stands among his houses and the houses for sale, and what a press of the key does there. At his own bed he sleeps; at the
    /// door of a house that is not his he can buy it; at a shop's counter, when no house claims him, he buys or tries on.
    /// </summary>
    public static class Doorstep
    {
        /// <summary>Within so many metres of his bed he can lie down.</summary>
        public const float AtBed = 1.7f;

        /// <summary>Within so many metres of the door of a house for sale he can buy it.</summary>
        public const float AtDoor = 3f;

        /// <summary>Within so many metres of his own front door he can reach it.</summary>
        public const float AtLeaf = 1.9f;

        /// <summary>The house he is at. Of several, the last in the list.</summary>
        public static HouseHere Among(IReadOnlyList<HouseNear> houses)
        {
            var here = new HouseHere(-1, HomeOffer.Nothing);
            for (int i = 0; i < houses.Count; i++)
            {
                HouseNear house = houses[i];
                if (house.Owned && house.ToBed < AtBed)
                {
                    here = new HouseHere(i, HomeOffer.Sleep);
                }
                else if (house.Owned && house.ToLeaf < AtLeaf)
                {
                    here = new HouseHere(i, house.Open ? HomeOffer.CloseDoor : HomeOffer.OpenDoor);
                }
                else if (!house.Owned && house.ToDoor < AtDoor)
                {
                    here = new HouseHere(i, HomeOffer.BuyHouse);
                }
            }
            return here;
        }

        /// <summary>
        /// What the key does. A shop is only looked for where no house claims him, so a shop comes first; one that asks no price lets
        /// him try things on.
        /// </summary>
        public static HomeDeed Deed(HomeOffer house, bool atShop, bool shopAsksNoPrice, bool menuOpen, bool pressed)
        {
            if (menuOpen || !pressed)
            {
                return HomeDeed.Nothing;
            }

            if (atShop)
            {
                return shopAsksNoPrice ? HomeDeed.OpenShop : HomeDeed.BuyAtCounter;
            }

            if (house == HomeOffer.Sleep)
            {
                return HomeDeed.Sleep;
            }

            if (house == HomeOffer.BuyHouse)
            {
                return HomeDeed.BuyHouse;
            }

            return house is HomeOffer.OpenDoor or HomeOffer.CloseDoor ? HomeDeed.TurnDoor : HomeDeed.Nothing;
        }
    }
}
