using UnityEngine;

namespace Idukki.Planning
{
    /// <summary>A place where something is built: where, how it is turned, how large and what.</summary>
    public struct Site
    {
        public Vector2 P;
        public float Yaw;
        public float PadHeight;
        public float Width;
        public float Depth;
        public bool Shop;
        public string Landmark;
        public int[] Trades;
        public int Open;
        public int Seed;
        public int Storeys;
        public WantedHome? Home;
    }

    /// <summary>A house to place: near which spot, how far from it, its price in rupees (0: his own) and its colours.</summary>
    public readonly struct WantedHome
    {
        public readonly string Name;
        public readonly Vector2 Near;
        public readonly float From;
        public readonly float To;
        public readonly int Price;
        public readonly Color Paint;
        public readonly Color Band;

        public WantedHome(string name, Vector2 near, float from, float to, int price, Color paint, Color band)
        {
            Name = name;
            Near = near;
            From = from;
            To = to;
            Price = price;
            Paint = paint;
            Band = band;
        }
    }
}
