namespace OpenWorld.Rules.Display
{
    /// <summary>What he can do here and now.</summary>
    public enum Offer
    {
        Nothing,
        GetIn,
        Talk,
        GetInOrTalk,

        /// <summary>The vehicle lies on its side: he can push it back onto its wheels.</summary>
        Right,
    }

    /// <summary>The line at the foot of the picture that says what he can do and with which key.</summary>
    public static class Prompts
    {
        const string AfterTheKey = "   ";
        const string BetweenTwo = "          ";

        public static Offer What(bool canGetIn, bool canRight, bool canTalk)
        {
            if (canRight && !canGetIn)
            {
                return Offer.Right;
            }

            if (canGetIn)
            {
                return canTalk ? Offer.GetInOrTalk : Offer.GetIn;
            }

            return canTalk ? Offer.Talk : Offer.Nothing;
        }

        /// <summary>
        /// The words for it. On a phone there are none: the button that does it is on the screen and says so itself, and there are no keys.
        /// </summary>
        public static string Words(Offer offer, string keyToGetIn, string keyToTalk, bool touch)
        {
            if (touch)
            {
                return "";
            }

            string getIn = keyToGetIn + AfterTheKey + "Get in";
            string talk = keyToTalk + AfterTheKey + "Talk";
            switch (offer)
            {
                case Offer.Right:
                    return keyToGetIn + AfterTheKey + "Push it back onto its wheels";
                case Offer.GetInOrTalk:
                    return getIn + BetweenTwo + talk;
                case Offer.GetIn:
                    return getIn;
                case Offer.Talk:
                    return talk;
                default:
                    return "";
            }
        }

        /// <summary>What a place or a job offers him, with its key. On a phone nothing: the words are on the button itself (Rules/Touch/TouchWords).</summary>
        public static string Words(string offered, string key, bool touch)
        {
            return touch || offered.Length == 0 ? "" : key + AfterTheKey + offered;
        }
    }
}
