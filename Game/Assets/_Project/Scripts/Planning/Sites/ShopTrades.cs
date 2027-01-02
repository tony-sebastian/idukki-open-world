using UnityEngine;

namespace Idukki.Planning
{
    /// <summary>
    /// Which shop is which. Every junction and village has its own order of trades, drawn from the place itself, so no two are alike: a tea shop, a bakery, a
    /// barber and a stationery shop are never far (one of the first two doors at any junction is a tea shop, and these four are always open), what else there
    /// is depends on whether it is a town or a hamlet, and each place has something it has more of. Where the map knows what a shop is, that is what stands
    /// there. A trade is a number: its place on the picture of boards (Bazaar.Trades).
    /// </summary>
    public static partial class ShopTrades
    {
        const int MostOpen = 60;
        const float NearJunction = 90f;
        const float OnTheMap = 16f;

        static readonly int[] Always = { 0, 1, 4, 3 };
        static readonly int[] Often = { 2, 12, 6, 7, 20, 13, 10, 22, 15, 5, 31, 30 };
        static readonly int[] InTowns = { 19, 11, 23, 26, 27, 28, 21, 29, 14, 6, 5, 31 };
        static readonly int[] InVillages = { 8, 9, 18, 25, 16, 24, 17, 21 };
        static readonly int[] More = { 8, 9, 18, 13, 28, 22, 5, 25, 12, 30 };

        /// <summary>What a kind of place in OpenStreetMap sells. Only the kind is used, never the name of the business.</summary>
        static int Known(string kind) =>
            kind switch
            {
                "cafe" or "tea" or "coffee" => 0,
                "bakery" => 1,
                "grocery" or "GROCERY" or "convenience" or "supermarket" or "general" or "variety_store" => 2,
                "stationery" => 3,
                "hairdresser" or "beauty" => 4,
                "clothes" => 5,
                "restaurant" or "food_court" => 6,
                "pharmacy" or "medical_supply" => 7,
                "trade" => 8,
                "hardware" or "paint" or "doors" => 10,
                "photo" => 11,
                "greengrocer" => 12,
                "seafood" => 13,
                "tailor" => 14,
                "shoes" => 15,
                "library" => 16,
                "agrarian" => 18,
                "jewelry" => 19,
                "motorcycle_repair" or "car_repair" or "tyres" => 21,
                "houseware" => 22,
                "gift" or "toys" => 23,
                "fast_food" => 24,
                "books" => 26,
                "electronics" or "electrical" => 27,
                "furniture" or "bed" => 28,
                "mobile_phone" or "computer" => 31,
                _ => -1,
            };

        /// <summary>How many doors a shop so wide has.</summary>
        public static int Units(float width) => Mathf.Clamp(Mathf.FloorToInt(width / 3.2f), 1, 4);

        /// <summary>Gives every shop of a square its trades, one for each door, and says which are open.</summary>
        public static void Assign(WorldWindow build) => new Assigning(build).Run();
    }
}
