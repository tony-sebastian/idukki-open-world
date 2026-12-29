namespace Idukki.Rules.Work
{
    /// <summary>What the driver is told as his work goes on.</summary>
    public enum RideNews
    {
        /// <summary>He has begun to look for passengers.</summary>
        Looking,

        /// <summary>Somebody is waiting for a ride.</summary>
        SomeoneWaits,

        /// <summary>The passenger has said where to; the fare is known.</summary>
        WhereTo,

        /// <summary>The passenger has paid; so much was earned.</summary>
        Earned,

        /// <summary>He stopped taking passengers.</summary>
        NoMore,

        /// <summary>He stopped while carrying one, who gets down without paying.</summary>
        GetsDownUnpaid,

        /// <summary>The passenger found nowhere he wanted to go and walked off.</summary>
        ChangedHisMind,
    }
}
