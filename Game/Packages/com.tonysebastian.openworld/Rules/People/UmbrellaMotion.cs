namespace OpenWorld.Rules.People
{
    /// <summary>How an umbrella goes up and comes down: raised first and then opened, folded first and then lowered.</summary>
    public sealed class UmbrellaMotion
    {
        const float RaisedIn = 0.55f; // seconds
        const float OpensIn = 0.65f;
        const float OpensFrom = 0.7f; // raised so far
        const float LoweredFrom = 0.35f; // open no further than this

        /// <summary>How far it is open, 0 to 1.</summary>
        public float Open { get; private set; }

        /// <summary>How far the arm is raised, 0 to 1.</summary>
        public float Raised { get; private set; }

        /// <summary>Something of it is to be seen in his hand.</summary>
        public bool Held { get; private set; }

        public void Step(float dt, UmbrellaIs now, bool sits)
        {
            bool up = now == UmbrellaIs.Up && !sits;
            Raised = Maths.Towards(Raised, up || Open > LoweredFrom ? 1f : 0f, dt / RaisedIn);
            Open = Maths.Towards(Open, up && Raised > OpensFrom ? 1f : 0f, dt / OpensIn);
            if (sits)
            {
                Raised = Open = 0f; // he folded it before he got in
            }

            Held = now != UmbrellaIs.Away || Raised > 0f;
        }
    }
}
