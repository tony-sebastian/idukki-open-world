namespace OpenWorld.Rules.Vehicles
{
    /// <summary>One point of an engine's full-throttle torque curve.</summary>
    public readonly struct TorquePoint
    {
        /// <summary>Engine speed, in turns a minute.</summary>
        public readonly float Rpm;

        /// <summary>Torque at the crank at that speed, in newton metres.</summary>
        public readonly float Nm;

        public TorquePoint(float rpm, float nm)
        {
            Rpm = rpm;
            Nm = nm;
        }
    }
}
