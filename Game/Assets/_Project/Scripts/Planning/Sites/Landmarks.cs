using UnityEngine;

namespace Idukki.Planning
{
    /// <summary>What stands at a junction and gives it its face.</summary>
    public static class Landmarks
    {
        static readonly string[] All = { "Shed", "TreeSeat", "PettyShop", "Lamp", "Well" };

        /// <summary>What stands at a junction, drawn from the place.</summary>
        public static string Of(Vector2 world) =>
            All[new System.Random(Mathf.RoundToInt(world.x) * 73856093 ^ Mathf.RoundToInt(world.y) * 19349663 ^ 77).Next(All.Length)];
    }
}
