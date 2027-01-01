namespace Idukki.Rules.Home
{
    /// <summary>What the game says at a bed, a door and a counter. Money comes in already written out ("Rs 1,200").</summary>
    public static class HomeWords
    {
        /// <summary>What can be done at a house, for the line on the screen; empty when nothing.</summary>
        public static string Offer(HomeOffer offer, string house, string price)
        {
            if (offer == HomeOffer.Sleep)
            {
                return "Sleep and save";
            }

            if (offer == HomeOffer.BuyHouse)
            {
                return $"Buy {house} for {price}";
            }

            return offer == HomeOffer.OpenDoor ? "Open the door"
                : offer == HomeOffer.CloseDoor ? "Close the door"
                : "";
        }

        /// <summary>What a shop offers at its counter: what it sells, and the price when it asks one.</summary>
        public static string AtCounter(string sells, string price, bool asksNoPrice)
        {
            return asksNoPrice ? sells : $"{sells}, {price}";
        }

        /// <summary>After he tried to buy at a counter: what he has left, or that it was not enough.</summary>
        public static string AfterTheCounter(bool bought, string money)
        {
            return bought ? $"You have {money} left" : NotEnough(money);
        }

        /// <summary>After he tried to buy a house.</summary>
        public static string AfterTheDoor(bool bought, string house, string money)
        {
            return bought ? $"{house} is yours" : NotEnough(money);
        }

        /// <summary>After he slept: whether the game was written to the disk.</summary>
        public static string AfterSleep(bool saved)
        {
            return saved ? "Saved" : "The game could not be saved: is the disk full?";
        }

        static string NotEnough(string money)
        {
            return $"You have {money}, not enough";
        }
    }
}
