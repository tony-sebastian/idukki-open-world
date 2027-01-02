namespace OpenWorld.Rules.Vehicles
{
    /// <summary>What a moment of time did to a vehicle that is burning or wrecked.</summary>
    public enum WhatBecameOfIt
    {
        /// <summary>Nothing new.</summary>
        Nothing,

        /// <summary>The fire has reached the tank: it explodes now.</summary>
        Explodes,

        /// <summary>The wreck has burnt out: the flames die.</summary>
        BurntOut,
    }
}
