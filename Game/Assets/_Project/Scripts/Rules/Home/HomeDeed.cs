namespace Idukki.Rules.Home
{
    /// <summary>What a press of the key does where he stands.</summary>
    public enum HomeDeed
    {
        /// <summary>Nothing.</summary>
        Nothing,

        /// <summary>The shop lets him try things on: its own screen opens.</summary>
        OpenShop,

        /// <summary>He buys what the shop sells at its counter.</summary>
        BuyAtCounter,

        /// <summary>He sleeps in his bed.</summary>
        Sleep,

        /// <summary>He buys the house at whose door he stands.</summary>
        BuyHouse,

        /// <summary>He opens his front door, or shuts it.</summary>
        TurnDoor,
    }
}
