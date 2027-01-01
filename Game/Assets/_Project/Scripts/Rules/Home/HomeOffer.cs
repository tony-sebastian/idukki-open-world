namespace Idukki.Rules.Home
{
    /// <summary>What a house offers him where he stands.</summary>
    public enum HomeOffer
    {
        /// <summary>Nothing: he is at no bed of his and at no door for sale.</summary>
        Nothing,

        /// <summary>His own bed: he can sleep, which heals him and saves the game.</summary>
        Sleep,

        /// <summary>The door of a house that is for sale.</summary>
        BuyHouse,

        /// <summary>His own front door, shut: he can open it, from inside and from outside.</summary>
        OpenDoor,

        /// <summary>His own front door, open.</summary>
        CloseDoor,
    }
}
