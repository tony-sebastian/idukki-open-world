using OpenWorld.Rules;

namespace Idukki.Rules.Nature
{
    /// <summary>
    /// Who is heard in the hills when: insects come and go by day and are the sound of the night; birds sleep, and sit the rain out in
    /// silence.
    /// </summary>
    public static class HillsChorus
    {
        const float InsectsByDay = 0.13f;
        const float InsectsByNight = 0.10f;
        const float RainSilences = 0.25f;
        const float Asleep = 0.6f;

        /// <summary>How much it is night to the animals, 0 to 1, for the sun's height in degrees.</summary>
        public static float Night(float sunHeight) => Maths.SmoothStep(0f, 1f, Maths.InverseLerp(2f, -6f, sunHeight));

        /// <summary>How loud the crickets of a visit are by day.</summary>
        public static float Visiting(float visit) => visit * InsectsByDay;

        /// <param name="visit">How far a visit of crickets has come in, 0 to 1.</param>
        /// <param name="sway">Any slow change between 0 and 1.</param>
        public static float Insects(float visit, float night, float sway)
        {
            return System.Math.Max(Visiting(visit), night * InsectsByNight * (0.75f + 0.25f * sway));
        }

        /// <summary>Insects are to be heard at all.</summary>
        public static bool InsectsAreOut(float visit, float night) => visit > 0f || night > 0.02f;

        /// <summary>At night all sleep but the owlet, and now and then a koel or a cuckoo that cannot wait for the morning.</summary>
        /// <param name="chance">A roll between 0 and 1.</param>
        public static bool Calls(string bird, float raining, float night, float chance)
        {
            if (raining > RainSilences)
            {
                return false;
            }

            if (night <= Asleep || bird == "owlet")
            {
                return true;
            }

            return bird is "koel" or "cuckoo" && chance < 0.15f;
        }
    }
}
