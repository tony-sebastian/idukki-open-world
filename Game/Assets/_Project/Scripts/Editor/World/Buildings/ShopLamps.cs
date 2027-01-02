using System.Linq;
using Idukki.Editor.Art;
using OpenWorld.Core;
using OpenWorld.Rules.World;
using OpenWorld.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Hangs the lamps in the shops: the old bulb, the CFL, the tube light and the LED of Tools/blender/make_shop_lamps.py. Which one a shop has is the rule's
    /// (<see cref="ShopLamp"/>).
    /// </summary>
    public static class ShopLamps
    {
        const string Dir = "Assets/_Project/Art/Buildings/Shops/Lamps/SM_Lamp_";
        const float Glows = 6f; // times white: a lamp one looks into is far brighter than what it lights
        const float SeenTo = 0.016f; // of the picture's height; smaller than that the light alone is seen

        // From the ceiling of a shop (3.2 m), in front of the fan; and under the low roof of the wooden box at the junction.
        static readonly Vector3 InAShop = new Vector3(0f, 2.25f, -0.7f);
        static readonly Vector3 InTheBox = new Vector3(0.25f, 1.9f, 0.5f);

        static readonly LampKind[] Kinds = { LampKind.Bulb, LampKind.Spiral, LampKind.Tube, LampKind.Led };

        /// <summary>The glass of one kind, one material for all of them: World/NightLights turns it up in the evening.</summary>
        public static Material Glass(LampKind kind) =>
            MaterialLibrary.Plain("M_Lamp_" + kind, new Color(0.90f, 0.90f, 0.87f), 0.75f, 0f, Color.black);

        /// <summary>All of them, as the evening wants them.</summary>
        public static NightLights.Glowing[] Evening() =>
            Kinds
                .Select(kind => new NightLights.Glowing
                {
                    Material = Glass(kind),
                    Day = Color.black,
                    Full = ShopLamp.Colour(kind).ToColour() * (Glows * ShopLamp.Strength(kind)),
                })
                .ToArray();

        /// <param name="chance">0 to 99, the shop's own number.</param>
        public static void Hang(Transform room, int chance, bool town)
        {
            LampKind kind = ShopLamp.Of(chance, town);
            Put(room, kind, kind.ToString(), InAShop);
        }

        /// <summary>The wooden box at the junction has an old bulb on a short wire.</summary>
        public static void HangInTheBox(Transform box) => Put(box, LampKind.Bulb, "BulbShort", InTheBox);

        static void Put(Transform room, LampKind kind, string model, Vector3 at)
        {
            var go = new GameObject("Lamp");
            go.transform.SetParent(room, false);
            go.transform.localPosition = at;
            go.AddComponent<HangingLamp>().Configure(kind);
            go.AddComponent<MeshFilter>().sharedMesh = MaterialLibrary
                .Load<GameObject>(Dir + model + ".fbx")
                .GetComponentInChildren<MeshFilter>()
                .sharedMesh;
            var draw = go.AddComponent<MeshRenderer>();
            draw.shadowCastingMode = ShadowCastingMode.Off;
            bool black = kind == LampKind.Bulb;
            draw.sharedMaterials = new[]
            {
                MaterialLibrary.Plain(black ? "M_Lamp_Holder_Black" : "M_Lamp_Holder_White", Color.white * (black ? 0.06f : 0.82f), 0.55f),
                Glass(kind),
            };
            var group = go.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(SeenTo, new Renderer[] { draw }) });
            group.RecalculateBounds();
        }
    }
}
