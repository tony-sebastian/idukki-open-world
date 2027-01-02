using System.Collections.Generic;
using System.IO;
using System.Linq;
using Idukki.Editor.Art;
using OpenWorld.Rules.World;
using OpenWorld.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Puts the trees of a square together into stretches of far forest: one shape for half a kilometre, a card of four points for each tree, one
    /// material for all kinds
    /// (shader OpenWorld/FarForest). The pictures are FarTreeBaker's, at half their size, in two texture arrays.
    /// </summary>
    public static class FarForestBaker
    {
        const float Stretch = ForestRuns.Across * TreeCells.Side;
        const int Most = 16000; // trees in a shape: four points each, and an index of 16 bits
        const float Piece = 32f; // of the sheet of lowest heights
        const int Columns = 8;
        const int ColourSide = FarTreeBaker.Views * FarTreeBaker.Cell / 2;
        const int FacingSide = ColourSide / 2;

        static readonly List<string> s_kinds = new List<string>();
        static Vector4[] s_ball;
        static Vector4[] s_reach;
        static Material s_look;

        struct Card
        {
            public Vector3 Foot;
            public ushort Turn;
            public ushort Wide;
            public ushort High;
            public ushort Which;
        }

        /// <summary>One material for all kinds of trees that have a far picture.</summary>
        public static void Begin(string gen, IEnumerable<VegetationFactory.Prototype> vegetation)
        {
            s_kinds.Clear();
            s_kinds.AddRange(vegetation.Select(v => v.Name).Where(n => File.Exists($"{gen}/Vegetation/T_{n}_Far_Colour.png")));
            Material[] cards = s_kinds.Select(n => MaterialLibrary.Load<Material>($"{gen}/Materials/M_{n}_Far.mat")).ToArray();
            s_ball = cards.Select(m => m.GetVector("_Ball")).ToArray();
            s_reach = cards.Select(m => m.GetVector("_Reach")).ToArray();
            Texture colours = Sheet(
                $"{gen}/Vegetation/T_Forest_Colours.png",
                s_kinds.Select(n => $"{gen}/Vegetation/T_{n}_Far_Colour.png").ToArray(),
                ColourSide,
                true
            );
            Texture facings = Sheet(
                $"{gen}/Vegetation/T_Forest_Facings.png",
                s_kinds.Select(n => $"{gen}/Vegetation/T_{n}_Far_Facing.png").ToArray(),
                FacingSide,
                false
            );
            var look = new Material(MaterialLibrary.Load<Shader>("Packages/com.tonysebastian.openworld/Shaders/FarForest.shader"));
            look.SetTexture("_Colours", colours);
            look.SetTexture("_Facings", facings);
            s_look = MaterialLibrary.Save(look, "M_Far_Forest");
        }

        /// <summary>The far forest of a square, beside its ground.</summary>
        public static void Plant(string gen, string square, Terrain terrain)
        {
            TerrainData ground = terrain.terrainData;
            int[] firstOfCell = CellAfterCell(ground);
            string[] kinds = ground.treePrototypes.Select(p => p.prefab.name.Substring("PF_".Length).Replace("_Solid", "")).ToArray();
            Dictionary<(int, int, int), List<Card>> places = ByStretches(ground, kinds);

            var root = new GameObject("Far Forest");
            root.transform.SetParent(terrain.transform, false);
            Object host = null;
            var stretches = new List<Mesh>();
            foreach (KeyValuePair<(int, int, int), List<Card>> place in places)
            {
                Mesh shape = Shape(
                    $"SM_Forest_{square}_{place.Key.Item1}_{place.Key.Item2}_{place.Key.Item3}",
                    place.Value,
                    new Vector2(place.Key.Item1, place.Key.Item2) * Stretch
                );
                if (host)
                {
                    AssetDatabase.AddObjectToAsset(shape, host);
                }
                else
                {
                    AssetDatabase.CreateAsset(host = shape, $"{gen}/Tiles/{square}_Forest.asset");
                }
                stretches.Add(shape);
            }

            var forest = root.AddComponent<FarForest>();
            forest.Configure(terrain, firstOfCell, Lowest(ground, terrain.transform.position.y));
            forest.Configure(stretches.ToArray(), s_look, Whole(s_ball), Whole(s_reach));
            Debug.Log($"IDUKKI_FOREST {square}: {places.Values.Sum(p => p.Count) / 4} far trees in {stretches.Count} stretches");
        }

        /// <summary>
        /// Puts the ground's trees in order, cell after cell, so that those of a cell are a run of numbers; where each cell begins.
        /// </summary>
        static int[] CellAfterCell(TerrainData ground)
        {
            int across = TreeCells.Across(ground.size.x);
            int Cell(TreeInstance tree)
            {
                Vector3 at = Vector3.Scale(tree.position, ground.size);
                return Mathf.Min(TreeCells.At(at.z), across - 1) * across + Mathf.Min(TreeCells.At(at.x), across - 1);
            }

            ground.SetTreeInstances(ground.treeInstances.OrderBy(Cell).ToArray(), false);
            int[] cells = ground.treeInstances.Select(Cell).ToArray();
            var first = new int[across * across + 1];
            for (int i = 0, cell = 0; cell <= across * across; cell++)
            {
                while (i < cells.Length && cells[i] < cell)
                {
                    i++;
                }
                first[cell] = i;
            }

            return first;
        }

        /// <summary>The trees that have a far picture, by the stretch they stand in; a stretch that is full begins another.</summary>
        static Dictionary<(int, int, int), List<Card>> ByStretches(TerrainData ground, string[] kinds)
        {
            var places = new Dictionary<(int, int, int), List<Card>>();
            foreach (TreeInstance tree in ground.treeInstances)
            {
                int kind = s_kinds.IndexOf(kinds[tree.prototypeIndex]);
                if (kind < 0)
                {
                    continue;
                }
                Vector3 at = Vector3.Scale(tree.position, ground.size);
                var where = (Mathf.FloorToInt(at.x / Stretch), Mathf.FloorToInt(at.z / Stretch), 0);
                while (places.TryGetValue(where, out List<Card> full) && full.Count >= Most * 4)
                {
                    where.Item3++;
                }
                if (!places.TryGetValue(where, out List<Card> cards))
                {
                    places[where] = cards = new List<Card>();
                }
                for (int corner = 0; corner < 4; corner++)
                {
                    cards.Add(
                        new Card
                        {
                            Foot = at,
                            Turn = Half(tree.rotation),
                            Wide = Half(tree.widthScale),
                            High = Half(tree.heightScale),
                            Which = Half(kind * 4 + corner),
                        }
                    );
                }
            }

            return places;
        }

        // The lowest height in each piece of 32 metres, in the world.
        static float[] Lowest(TerrainData ground, float foot)
        {
            int across = Mathf.RoundToInt(ground.size.x / Piece);
            int res = ground.heightmapResolution;
            float[,] heights = ground.GetHeights(0, 0, res, res);
            var lowest = new float[across * across];
            for (int i = 0; i < lowest.Length; i++)
            {
                int x0 = i % across * (res - 1) / across;
                int z0 = i / across * (res - 1) / across;
                float least = 1f;
                for (int z = z0; z <= z0 + (res - 1) / across; z++)
                {
                    for (int x = x0; x <= x0 + (res - 1) / across; x++)
                    {
                        least = Mathf.Min(least, heights[z, x]);
                    }
                }

                lowest[i] = foot + least * ground.size.y;
            }

            return lowest;
        }

        static Mesh Shape(string name, List<Card> cards, Vector2 from)
        {
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt16 };
            mesh.SetVertexBufferParams(
                cards.Count,
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float16, 4)
            );
            mesh.SetVertexBufferData(cards.ToArray(), 0, 0, cards.Count);
            var index = new ushort[cards.Count / 4 * 6];
            for (int tree = 0, i = 0; i < index.Length; tree += 4)
            {
                foreach (int corner in new[] { 0, 1, 2, 0, 2, 3 })
                {
                    index[i++] = (ushort)(tree + corner);
                }
            }

            mesh.SetIndexBufferParams(index.Length, IndexFormat.UInt16);
            mesh.SetIndexBufferData(index, 0, 0, index.Length);
            mesh.SetSubMeshes(Parts(cards, from), MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
            mesh.bounds = mesh.GetSubMesh(ForestRuns.Whole).bounds;
            mesh.UploadMeshData(false);
            return mesh;
        }

        // The whole of it, and of each row every run of cells. The trees lie cell after cell (CellAfterCell).
        static SubMeshDescriptor[] Parts(List<Card> cards, Vector2 begins)
        {
            const int across = ForestRuns.Across;
            int Cell(Card card) =>
                Mathf.Clamp(TreeCells.At(card.Foot.z - begins.y), 0, across - 1) * across
                + Mathf.Clamp(TreeCells.At(card.Foot.x - begins.x), 0, across - 1);

            int[] cells = cards.Select(Cell).ToArray();
            int First(int cell) => System.Array.FindIndex(cells, c => c >= cell) is int at and >= 0 ? at : cells.Length;
            var parts = new SubMeshDescriptor[ForestRuns.Count];
            parts[ForestRuns.Whole] = Run(cards, 0, cards.Count);
            for (int run = 0; run < across * across * across; run++)
            {
                int row = run / (across * across);
                int from = run / across % across;
                int to = run % across;
                if (from <= to)
                {
                    parts[ForestRuns.Part(row, from, to)] = Run(cards, First(row * across + from), First(row * across + to + 1));
                }
            }

            return parts;
        }

        static SubMeshDescriptor Run(List<Card> cards, int from, int to)
        {
            var room = new Bounds(from < to ? cards[from].Foot : Vector3.zero, Vector3.zero);
            for (int i = from; i < to; i++)
            {
                room.Encapsulate(cards[i].Foot);
            }

            // The crowns stand out to the sides and up: no tree is higher than 35 metres.
            room.SetMinMax(room.min - new Vector3(12f, 2f, 12f), room.max + new Vector3(12f, 35f, 12f));
            return new SubMeshDescriptor(from / 4 * 6, (to - from) / 4 * 6)
            {
                bounds = room,
                firstVertex = from,
                vertexCount = to - from,
            };
        }

        static ushort Half(float value) => Mathf.FloatToHalf(value);

        // A shader keeps the length an array had when it was first set.
        static Vector4[] Whole(Vector4[] some) => some.Concat(Enumerable.Repeat(Vector4.one, 32)).Take(32).ToArray();

        static Texture2DArray Sheet(string path, string[] pictures, int side, bool colour)
        {
            int rows = (pictures.Length + Columns - 1) / Columns;
            int wide = side * Columns;
            int high = side * rows;
            var sheet = new Color32[wide * high];
            for (int p = 0; p < pictures.Length; p++)
            {
                Put(pictures[p], side, sheet, wide, p % Columns * side, (rows - 1 - p / Columns) * side);
            }
            var whole = new Texture2D(wide, high, TextureFormat.RGBA32, false);
            whole.SetPixels32(sheet);
            File.WriteAllBytes(path, whole.EncodeToPNG());
            Object.DestroyImmediate(whole);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var how = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = new TextureImporterSettings();
            how.ReadTextureSettings(settings);
            settings.textureShape = TextureImporterShape.Texture2DArray;
            settings.flipbookColumns = Columns;
            settings.flipbookRows = rows;
            settings.sRGBTexture = colour;
            settings.alphaIsTransparency = false;
            settings.mipmapEnabled = true;
            settings.wrapMode = TextureWrapMode.Clamp;
            settings.filterMode = FilterMode.Bilinear;
            settings.streamingMipmaps = false;
            how.SetTextureSettings(settings);
            how.maxTextureSize = 8192;
            how.textureCompression = TextureImporterCompression.Compressed;
            foreach (string platform in new[] { "Android", "iPhone", "Standalone" })
            {
                TextureImporterPlatformSettings own = how.GetPlatformTextureSettings(platform);
                if (!own.overridden)
                {
                    continue;
                }
                own.maxTextureSize = 8192;
                how.SetPlatformTextureSettings(own);
            }

            how.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2DArray>(path);
        }

        // Half as large; what is not covered does not darken what is.
        static void Put(string picture, int side, Color32[] sheet, int wide, int x0, int y0)
        {
            var from = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            from.LoadImage(File.ReadAllBytes(picture));
            Color32[] all = from.GetPixels32();
            int n = from.width / side;
            int full = from.width;
            Object.DestroyImmediate(from);
            for (int y = 0; y < side; y++)
            {
                for (int x = 0; x < side; x++)
                {
                    int r = 0;
                    int g = 0;
                    int b = 0;
                    int a = 0;
                    for (int k = 0; k < n * n; k++)
                    {
                        Color32 c = all[(y * n + k / n) * full + x * n + k % n];
                        r += c.r;
                        g += c.g;
                        b += c.b;
                        a += c.a;
                    }

                    int parts = n * n;
                    sheet[(y0 + y) * wide + x0 + x] = new Color32(
                        (byte)(r / parts),
                        (byte)(g / parts),
                        (byte)(b / parts),
                        (byte)(a / parts)
                    );
                }
            }
        }
    }
}
