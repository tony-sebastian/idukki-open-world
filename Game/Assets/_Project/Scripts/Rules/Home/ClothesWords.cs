namespace Idukki.Rules.Home
{
    /// <summary>What a textile shop says. Money comes in already written out ("Rs 1,200").</summary>
    public static class ClothesWords
    {
        public const string HowTo = "Click to try it on. Drag beside him to turn him.";
        public const string NotEnough = "You have not enough money for this.";

        /// <summary>Beside a piece of clothing: that he wears it, that it is his, or what it costs.</summary>
        public static string Beside(bool wears, bool owns, string price)
        {
            if (wears)
            {
                return "Wearing";
            }

            return owns ? "Yours" : price;
        }

        public static string OnTheButton(bool owns) => owns ? "Wear" : "Buy and wear";

        public static string AfterIt(bool bought) => bought ? "It is yours." : "You are wearing it.";

        public static string Purse(string money) => $"You have {money}";
    }
}
