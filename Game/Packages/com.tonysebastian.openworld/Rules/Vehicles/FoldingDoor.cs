namespace OpenWorld.Rules.Vehicles
{
    /// <summary>A bus's door: open only while the bus stands, and shut before it goes. It is two leaves that bend inwards in the middle and lie together at the
    /// front post (the owner, 2027-01-01).</summary>
    public sealed class FoldingDoor
    {
        /// <summary>How far it turns round its front edge, in degrees.</summary>
        public const float Widest = 80f;

        const float Takes = 1.4f; // seconds from shut to open
        const float Stands = 1f; // km/h: slower than this the bus stands

        /// <summary>0 shut, 1 open.</summary>
        public float Open { get; private set; }

        /// <summary>The leaf at the front post. It begins and ends its swing gently; less than nothing is into the bus.</summary>
        public float Degrees => -Widest * Maths.SmoothStep(0f, 1f, Open);

        /// <summary>The second leaf on the first: twice as far back, so that its free edge stays in the line of the doorway.</summary>
        public float SecondDegrees => -2f * Degrees;

        /// <summary>A step of time. True when the door has moved.</summary>
        /// <param name="wanted">The bus is at a stop, or its driver has it to himself.</param>
        public bool Step(bool wanted, float kmh, float seconds)
        {
            float had = Open;
            float to = wanted && kmh > -Stands && kmh < Stands ? 1f : 0f;
            Open = Maths.Towards(Open, to, seconds / Takes);
            return Open != had;
        }
    }
}
