namespace Idukki.Rules.Work
{
    /// <summary>What the driver is told as a load goes its way.</summary>
    public enum DeliveryNews
    {
        /// <summary>The sacks are being put on.</summary>
        Loading,

        /// <summary>Where the load goes; the pay is known.</summary>
        WhereTo,

        /// <summary>He gave the load back.</summary>
        GivenBack,

        /// <summary>He drove off before it was on.</summary>
        DroveOffWithoutIt,

        /// <summary>The vehicle is gone, far behind him, or burning: the load with it.</summary>
        Lost,

        /// <summary>All of it arrived; so much was earned.</summary>
        DeliveredWhole,

        /// <summary>Some of it was spoilt on the way; so much was earned.</summary>
        DeliveredSpoilt,
    }
}
