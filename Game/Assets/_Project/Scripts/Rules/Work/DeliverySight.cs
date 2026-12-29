namespace Idukki.Rules.Work
{
    /// <summary>What is seen of a load on its way at one moment.</summary>
    public struct DeliverySight
    {
        /// <summary>The vehicle is gone, he has left it far behind, or it is burning.</summary>
        public bool VehicleLost;

        /// <summary>How fast the vehicle goes.</summary>
        public float SpeedKmh;

        /// <summary>Metres from the vehicle to where the load is to go.</summary>
        public float ToDestination;

        /// <summary>The way there is shown on the map.</summary>
        public bool WayIsShown;
    }
}
