namespace OpenWorld.Rules.OnFoot
{
    /// <summary>
    /// Who is switched on: the vehicle's controls, his own legs, and the camera that goes with each. One place decides, so the pieces can never disagree.
    /// </summary>
    public readonly struct InCharge
    {
        readonly bool _driving;
        readonly bool _live;
        readonly bool _awake;

        /// <param name="driving">He is at the wheel, not on foot.</param>
        /// <param name="suspended">Cameras and controls are with somebody else (god mode).</param>
        /// <param name="down">He is knocked out: he is seen, and does nothing.</param>
        public InCharge(bool driving, bool suspended, bool down)
        {
            _driving = driving;
            _live = !suspended;
            _awake = _live && !down;
        }

        /// <summary>Whether the key to get in or out is listened to.</summary>
        public static bool MayGetInOrOut(bool suspended, bool menuOpen, bool down, bool pushesAVehicle)
        {
            return !suspended && !menuOpen && !down && !pushesAVehicle;
        }

        /// <summary>The vehicle answers his hands.</summary>
        public bool Wheel => _awake && _driving;

        /// <summary>His legs answer him.</summary>
        public bool Legs => _awake && !_driving;

        /// <summary>He takes up space of his own: not at the wheel, where the vehicle does.</summary>
        public bool Body => !_driving;

        /// <summary>The camera behind the vehicle.</summary>
        public bool RoadCamera => _live && _driving;

        /// <summary>The camera of one on foot.</summary>
        public bool FootCamera => _live && !_driving;
    }
}
