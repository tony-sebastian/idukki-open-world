using System.Globalization;

namespace Idukki.Rules.Work
{
    /// <summary>What is said and written about a ride.</summary>
    public static class RideWords
    {
        static readonly Spoken[] Going =
        {
            new Spoken("{0} vare pokanam.", "I need to go to {0}."),
            new Spoken("{0} pokumo, chetta?", "Will you go to {0}, brother?"),
            new Spoken("{0}, pathukke poyal mathi.", "{0}. No hurry, go gently."),
        };

        /// <summary>What can be done at the wheel of something that carries: a load that waits here first; passengers are offered only for a moment.</summary>
        /// <param name="free">He carries nobody and nothing.</param>
        public static string Offer(bool free, string load, bool justGotIn)
        {
            if (!free)
            {
                return "";
            }

            if (load.Length > 0)
            {
                return load;
            }

            return justGotIn ? "Take passengers" : "";
        }

        /// <summary>What the player reads. A ride that begins or ends is told with its figures (<see cref="To"/>, <see cref="Earned"/>).</summary>
        public static string Notice(RideNews news)
        {
            return news switch
            {
                RideNews.Looking => "Looking for passengers",
                RideNews.SomeoneWaits => "Someone is waiting for a ride",
                RideNews.NoMore => "No more passengers for now",
                RideNews.GetsDownUnpaid => "Your passenger gets down without paying",
                RideNews.ChangedHisMind => "He has changed his mind",
                _ => "",
            };
        }

        /// <param name="which">Any number: which of the ways to ask.</param>
        public static Spoken WhereTo(string place, int which)
        {
            Spoken one = Going[which % Going.Length];
            return new Spoken(
                string.Format(CultureInfo.InvariantCulture, one.Said, place),
                string.Format(CultureInfo.InvariantCulture, one.Means, place)
            );
        }

        public static Spoken Thanks(int bumps)
        {
            if (bumps == 0)
            {
                return new Spoken("Valare nannayi, balance vecho.", "Very good, keep the change.");
            }

            if (bumps < 3)
            {
                return new Spoken("Ithirikkoode sookshichu odikkanam.", "You should drive a little more carefully.");
            }

            return new Spoken("Ente daivame! Ini njan nadannolam.", "My God! From now on I walk.");
        }

        public static string To(string place, string rupees) => $"To {place}: {rupees}";

        public static string Earned(string rupees) => $"{rupees} earned";
    }
}
