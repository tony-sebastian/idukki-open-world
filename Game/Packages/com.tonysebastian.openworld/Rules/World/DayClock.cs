namespace OpenWorld.Rules.World
{
    /// <summary>
    /// The hour of the day. A day of the game lasts an hour and a quarter of the player's, fifty minutes of it light: the clock runs faster by night
    /// than by day. Others (read 2027-01-01): GTA V and Red Dead Redemption 2 48 minutes, the night twice as fast; Skyrim 72; The Witcher 3 96;
    /// Cyberpunk 2077 three hours.
    /// </summary>
    public sealed class DayClock
    {
        /// <summary>Minutes of the player's time from dawn to dusk.</summary>
        public const float DayMinutes = 50f;

        /// <summary>Minutes of the player's time from dusk to dawn.</summary>
        public const float NightMinutes = 25f;

        /// <summary>The hour the light comes.</summary>
        public const float Dawn = 6f;

        /// <summary>The hour the light goes.</summary>
        public const float Dusk = 18.5f;

        /// <summary>The hour he wakes when he has slept.</summary>
        public const float MorningHour = 6.6f;

        const float NightBelow = -3f;

        public DayClock(float hour)
        {
            Hour = Maths.Repeat(hour, 24f);
            Gone = Hour;
        }

        /// <summary>Hours since midnight, 0 to 24.</summary>
        public float Hour { get; private set; }

        /// <summary>Hours gone by in all, counted on through every midnight: what the stars turn by.</summary>
        public double Gone { get; private set; }

        /// <summary>Stands still when true: for tests, pictures and the story.</summary>
        public bool Held { get; private set; }

        /// <summary>The sun is well below the horizon.</summary>
        public bool IsNight => SunAndMoon.Elevation(Hour) < NightBelow;

        /// <summary>People have gone to bed: 0 in the evening, 1 from about eleven until five.</summary>
        public float Late
        {
            get
            {
                if (Hour > 12f)
                {
                    return Maths.InverseLerp(20.5f, 23.3f, Hour);
                }

                return 1f - Maths.InverseLerp(4.6f, 5.8f, Hour);
            }
        }

        /// <summary>The time as a person says it, to five minutes: "9:35 am".</summary>
        public string Text
        {
            get
            {
                int minutes = (int)(Hour * 60f) / 5 * 5;
                int hour = minutes / 60;
                int onTheDial = (hour + 11) % 12 + 1;
                string half = hour < 12 ? "am" : "pm";
                return $"{onTheDial}:{minutes % 60:00} {half}";
            }
        }

        /// <summary>Puts the clock forward to an hour; the time between counts as gone by.</summary>
        public void Set(float hour)
        {
            Gone += Maths.Repeat(hour - Hour, 24f);
            Hour = Maths.Repeat(hour, 24f);
        }

        /// <summary>Sets the hour and stops the clock there.</summary>
        public void Hold(float hour)
        {
            Set(hour);
            Held = true;
        }

        /// <summary>Lets the clock run again.</summary>
        public void Release()
        {
            Held = false;
        }

        /// <summary>He sleeps until the morning.</summary>
        public void ToMorning()
        {
            if (!Held)
            {
                Set(MorningHour);
            }
        }

        /// <summary>One step of the player's time, in seconds.</summary>
        public void Step(float dt)
        {
            if (Held || dt <= 0f)
            {
                return;
            }

            bool light = Hour > Dawn && Hour < Dusk;
            float hoursAMinute = light ? (Dusk - Dawn) / DayMinutes : (24f - Dusk + Dawn) / NightMinutes;
            float step = dt / 60f * hoursAMinute;
            Hour = Maths.Repeat(Hour + step, 24f);
            Gone += step;
        }
    }
}
