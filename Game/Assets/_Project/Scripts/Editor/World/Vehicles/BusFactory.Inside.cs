using Idukki.Editor.Art;
using OpenWorld.World;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class BusFactory
    {
        static Material Lining() => MaterialLibrary.Plain("M_Bus_Lining", new Color(0.847f, 0.831f, 0.776f), 0.2f, 0f, Color.black);

        static Material CabinLight() => MaterialLibrary.Plain("M_Bus_CabinLight", new Color(0.91f, 0.90f, 0.86f), 0.5f, 0f, Color.black);

        static Material Curtain() => MaterialLibrary.Plain("M_Bus_Curtain", new Color(0.804f, 0.714f, 0.549f), 0.05f, 0f, Color.black);

        static Material Seat(Kind kind) => MaterialLibrary.Plain($"M_Bus_{kind.Name}_Seat", kind.Seat, 0.3f);

        /// <summary>In the evening the lamps under the roof burn, and the walls, the ceiling, the curtains and the seats get some of their light.</summary>
        public static NightLights.Glowing[] Evening() =>
            new[]
            {
                new NightLights.Glowing
                {
                    Material = CabinLight(),
                    Day = Color.black,
                    Full = new Color(4.6f, 4.8f, 5f),
                },
                new NightLights.Glowing
                {
                    Material = Lining(),
                    Day = Color.black,
                    Full = new Color(0.20f, 0.21f, 0.21f),
                },
                Lit(Curtain(), new Color(0.045f, 0.040f, 0.031f)),
                Lit(Seat(Minnal), Color.white * 0.35f), // of its own colour
                Lit(Seat(SuperFast), Color.white * 0.35f),
            };

        static NightLights.Glowing Lit(Material material, Color full) =>
            new NightLights.Glowing
            {
                Material = material,
                Day = Color.black,
                Full = full,
            };
    }
}
