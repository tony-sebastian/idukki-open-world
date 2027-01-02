namespace OpenWorld.Rules.Vehicles
{
    /// <summary>How well a vehicle is heard from where the ear is. Beyond its reach it is not heard, and then its sound need not be made at all.</summary>
    public static class Hearing
    {
        /// <summary>How far a vehicle is heard on a phone, in metres: its small speaker gives nothing of what is farther off.</summary>
        public const float OnAPhone = 120f;

        /// <summary>The part of its reach within which a vehicle is heard as it is. Beyond that it fades.</summary>
        public const float AsItIs = 0.35f;

        public static float Reach(float metres, bool phone)
        {
            return phone && metres > OnAPhone ? OnAPhone : metres;
        }

        /// <summary>1 near by, falling evenly to 0 where its reach ends.</summary>
        public static float Share(float distance, float reach)
        {
            float near = reach * AsItIs;
            return 1f - Maths.SmoothStep(0f, 1f, (distance - near) / (reach - near));
        }
    }
}
