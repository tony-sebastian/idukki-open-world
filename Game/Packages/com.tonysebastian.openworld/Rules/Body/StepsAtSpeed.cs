using System;

namespace OpenWorld.Rules.Body
{
    /// <summary>
    /// How long a step and how many of them: which captured walk somebody is shown in and how fast it is played, so that the foot he stands on stays where he
    /// set it. People who walk slower take both shorter and fewer steps, each by about the root of it.
    /// </summary>
    public static class StepsAtSpeed
    {
        const float Stands = 0.2f;
        const float Slowest = 0.6f;

        /// <param name="speed">How fast he goes, in metres a second.</param>
        /// <param name="walk">The speed of the captured walk.</param>
        /// <param name="run">The speed of the captured run.</param>
        /// <param name="size">How long his legs are beside those the movements are measured on.</param>
        /// <param name="steps">How many steps he takes beside others: 1.1 is a tenth more, each as much shorter.</param>
        public static (float Clip, float Rate) For(float speed, float walk, float run, float size = 1f, float steps = 1f)
        {
            float own = speed / size;
            if (speed < Stands)
            {
                return (own, 1f);
            }

            float rate = steps * Maths.Clamp(MathF.Sqrt(own / walk), Slowest, 1f);
            float clip = own / rate;
            return clip <= run ? (clip, rate) : (run, own / run);
        }
    }
}
