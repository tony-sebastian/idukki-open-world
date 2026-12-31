namespace Idukki.Rules.Work
{
    /// <summary>What a trader gives to carry, and what is said and written about it.</summary>
    public sealed class Load
    {
        public static readonly Load[] All =
        {
            new Load("Cardamom traders", "cardamom", "elakka"),
            new Load("Pepper and coffee", "pepper", "kurumulaku"),
            new Load("Rice and flour mill", "rice", "ari"),
            new Load("Seeds and manure", "manure", "valam"),
            new Load("Vegetables and fruits", "vegetables", "pachakkari"),
        };

        readonly string _said;

        Load(string trade, string name, string said)
        {
            Trade = trade;
            Name = name;
            _said = said;
        }

        /// <summary>What the trader's board says.</summary>
        public string Trade { get; }

        public string Name { get; }

        /// <summary>What the trader with that board gives; none if he sells something else.</summary>
        public static Load Of(string trade)
        {
            foreach (Load load in All)
            {
                if (load.Trade == trade)
                {
                    return load;
                }
            }

            return null;
        }

        public static Spoken Thanks(bool allOfIt)
        {
            return allOfIt
                ? new Spoken("Ellam bhadram. Nandi.", "All of it safe. Thank you.")
                : new Spoken("Kurachu poyallo. Saramilla.", "Some of it is spoilt. Never mind.");
        }

        /// <summary>What the player reads. Where it goes and what it earned is told with its figures (<see cref="RideWords"/>).</summary>
        public string Notice(DeliveryNews news)
        {
            return news switch
            {
                DeliveryNews.Loading => $"Loading {Name}",
                DeliveryNews.GivenBack => "The load is given back",
                DeliveryNews.DroveOffWithoutIt => "He drove off without the load",
                DeliveryNews.Lost => "The load is lost",
                _ => "",
            };
        }

        public Spoken WhereTo(string place)
        {
            return new Spoken($"Ee {_said} {place} vare ethikkanam. Sookshichu.", $"Take this {Name} to {place}. Mind how you go.");
        }
    }
}
