namespace Idukki.Rules.Work
{
    /// <summary>Where a driver who carries goods is in his work.</summary>
    public enum DeliveryStage
    {
        /// <summary>Nothing to carry.</summary>
        None,

        /// <summary>The sacks are being put on.</summary>
        Loading,

        /// <summary>On the way with them.</summary>
        Carrying,
    }
}
