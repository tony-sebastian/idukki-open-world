using Idukki.Editor.Art;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Makes the further shape of a house one stuff, and so one draw: what its materials look like from there becomes the colour of its points. Only the tiles
    /// of a roof keep their picture (shader OpenWorld/Far House).
    /// </summary>
    public static class FarHouse
    {
        const float Painted = 1f;
        const float Tiled = 0.5f;
        const float Window = 0f;

        static Material _all;
        static Material _tiles;
        static Material _glass;

        /// <summary>The one material of every house from further off.</summary>
        public static Material All => _all;

        public static void Begin(Material tiles, Material glass)
        {
            _tiles = tiles;
            _glass = glass;
            var made = new Material(MaterialLibrary.Load<Shader>("Packages/com.tonysebastian.openworld/Shaders/FarHouse.shader"))
            {
                name = "M_House_Far",
            };
            made.SetTexture("_Tiles", tiles.GetTexture("_BaseMap"));
            made.SetFloat("_TilesPerMetre", tiles.GetTextureScale("_BaseMap").x);
            made.SetColor("_TilesMean", PictureColour.Mean(tiles.GetTexture("_BaseMap"), new Rect(0f, 0f, 1f, 1f)).gamma);
            made.SetTexture("_Grime", MaterialLibrary.Grime);
            _all = MaterialLibrary.Save(made, "M_House_Far");
        }

        /// <param name="stuffs">The material of each part of the shape.</param>
        public static void Flatten(Mesh shape, Material[] stuffs)
        {
            var colours = new Color[shape.vertexCount];
            Vector2[] uv = shape.uv;
            for (int part = 0; part < shape.subMeshCount; part++)
            {
                Colour(shape.GetTriangles(part), stuffs[part], uv, colours);
            }

            int[] triangles = shape.triangles;
            shape.subMeshCount = 1;
            shape.SetTriangles(triangles, 0);
            shape.colors = colours;
            shape.tangents = null;
        }

        static void Colour(int[] triangles, Material stuff, Vector2[] uv, Color[] colours)
        {
            float kind =
                stuff == _tiles ? Tiled
                : stuff == _glass ? Window
                : Painted;
            Texture picture = stuff.HasProperty("_BaseMap") ? stuff.GetTexture("_BaseMap") : null;
            bool repeats = picture && stuff.GetTextureScale("_BaseMap").x != 1f;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Rect of = repeats || !picture ? new Rect(0f, 0f, 1f, 1f) : Around(uv, triangles, i);
                Color c = stuff.GetColor("_BaseColor").linear;
                c *= stuff.HasProperty("_Mean") ? stuff.GetFloat("_Mean") : 1f;
                if (picture)
                {
                    c *= PictureColour.Mean(picture, of);
                }

                var kept = new Color(Mathf.Sqrt(c.r), Mathf.Sqrt(c.g), Mathf.Sqrt(c.b), kind);
                for (int k = 0; k < 3; k++)
                {
                    colours[triangles[i + k]] = kept;
                }
            }
        }

        // The part of a picture a triangle shows: a sign or a shelf of goods is one of many in a sheet.
        static Rect Around(Vector2[] uv, int[] triangles, int i)
        {
            Vector2 a = uv[triangles[i]];
            Vector2 b = uv[triangles[i + 1]];
            Vector2 c = uv[triangles[i + 2]];
            Vector2 low = Vector2.Min(a, Vector2.Min(b, c));
            Vector2 high = Vector2.Max(a, Vector2.Max(b, c));
            return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
        }
    }
}
