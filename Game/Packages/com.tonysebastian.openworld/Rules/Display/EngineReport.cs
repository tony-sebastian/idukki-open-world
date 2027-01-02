using OpenWorld.Rules.Vehicles;

namespace OpenWorld.Rules.Display
{
    /// <summary>What the panel says of a vehicle that has been in a crash.</summary>
    public enum EngineLook
    {
        Whole,
        Damaged,
        Worn,
        Bad,
    }

    /// <summary>The state of a vehicle in a word, and how its bar looks. Nothing is shown of a whole one.</summary>
    public readonly struct EngineReport
    {
        public readonly EngineLook Look;
        public readonly string Words;

        EngineReport(EngineLook look, string words)
        {
            Look = look;
            Words = words;
        }

        /// <param name="health">What is left of it, of <see cref="Condition.Full"/>.</param>
        public static EngineReport Of(float health, bool onFire, bool wrecked)
        {
            if (health >= Condition.Full - 0.5f)
            {
                return new EngineReport(EngineLook.Whole, "");
            }

            if (wrecked)
            {
                return new EngineReport(EngineLook.Bad, "Wrecked");
            }

            if (onFire)
            {
                return new EngineReport(EngineLook.Bad, "On fire: get out");
            }

            if (health < Condition.Fails)
            {
                return new EngineReport(EngineLook.Bad, "Engine failing");
            }

            if (health < Condition.Smokes)
            {
                return new EngineReport(EngineLook.Worn, "Engine smoking");
            }

            return new EngineReport(EngineLook.Damaged, "Damaged");
        }
    }
}
