namespace Idukki.Rules.Work
{
    /// <summary>What is seen of a ride at one moment: plain figures, filled in by whoever looks at the vehicle and the passenger.</summary>
    public struct RideSight
    {
        /// <summary>He sits at the wheel of the vehicle the work began in.</summary>
        public bool AtTheWheel;

        /// <summary>That vehicle still exists.</summary>
        public bool VehicleThere;

        /// <summary>How fast the vehicle goes.</summary>
        public float SpeedKmh;

        /// <summary>The passenger is there and alive.</summary>
        public bool PassengerThere;

        /// <summary>He still stands waiting and willing (not frightened off, not gone).</summary>
        public bool PassengerWaits;

        /// <summary>Metres from the vehicle to the passenger.</summary>
        public float ToPassenger;

        /// <summary>Metres from the passenger to the door he gets in by.</summary>
        public float PassengerToDoor;

        /// <summary>Metres from the vehicle to where the passenger wants to go.</summary>
        public float ToDestination;

        /// <summary>The way to the place is shown on the map.</summary>
        public bool WayIsShown;
    }
}
