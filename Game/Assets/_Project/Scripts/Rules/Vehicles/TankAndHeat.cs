namespace Idukki.Rules.Vehicles
{
    /// <summary>What the two small dials show: how full the tank is and how warm the engine.</summary>
    public sealed class TankAndHeat
    {
        const float Reserve = 0.05f;
        const float WarmedUp = 0.48f;
        const float WarmsPerSecond = 0.012f;
        const float CoolsPerSecond = 0.002f;
        const float BurnsIdling = 0.06f;
        const float BurnsPerSecond = 7.5e-5f;

        /// <summary>
        /// How full the tank is, 0 to 1: a full one lasts about 300 km on these hills. It is filled at home over night; the last twentieth is a reserve that
        /// does not run out.
        /// </summary>
        public float Fuel { get; private set; } = 0.8f;

        /// <summary>The engine's warmth, 0 cold to 1 boiling: about half when warm, more on a long climb in a low gear.</summary>
        public float Heat { get; private set; }

        public void Fill() => Fuel = 1f;

        /// <param name="load">How hard the engine works, 0 to 1.</param>
        public void Step(bool runs, float load, float kmh, float dt)
        {
            if (!runs)
            {
                Heat = Maths.Towards(Heat, 0f, dt * CoolsPerSecond);
                return;
            }

            float slowly = Maths.InverseLerp(45f, 8f, kmh);          // little air through the radiator
            Heat = Maths.Towards(Heat, WarmedUp + 0.30f * load * slowly + 0.10f * load, dt * WarmsPerSecond);
            Fuel = System.Math.Max(Reserve, Fuel - dt * (BurnsIdling + load) * BurnsPerSecond);
        }
    }
}
