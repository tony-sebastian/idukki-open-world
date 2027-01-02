using System.IO;
using System.Threading.Tasks;
using Idukki.Editor.Art;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>
    /// The far tree: 256 pictures of the real one (16 x 16, from all round and above) in two textures, colour with cover and facing with depth, and the one
    /// card that shows them (Shaders/FarTree.shader).
    /// Nothing of the light is in the pictures, so a far hill is lit by the same sun as the trees one stands under. From the owner's video of 2026-12-29
    /// (owner-videos.md, number 7).
    /// </summary>
    public static partial class FarTreeBaker
    {
        public const int Views = 16;
        public const int Cell = 128;
        const int Whole = Views * Cell; // the picture's side, in points
        const int Finer = 2; // views a side; points a side of one view; drawn this much larger, then made smaller

        /// <summary>The direction a view was taken from: the upper half of all directions unfolded from a square. The same sum as in the shader.</summary>
        public static Vector3 From(int across, int up)
        {
            float ex = across / (Views - 1f) * 2f - 1f;
            float ey = up / (Views - 1f) * 2f - 1f;
            float px = (ex + ey) * 0.5f;
            float py = (ex - ey) * 0.5f;
            return new Vector3(px, 1f - Mathf.Abs(px) - Mathf.Abs(py), py).normalized;
        }

        public static (Mesh card, Material look) Bake(string gen, string name, Mesh mesh, Material[] parts, Bounds b)
        {
            Vector3 middle = b.center;
            float wide = 0f;
            float high = 0f;
            float radius = 0f;
            MeasureTree(mesh, middle, ref wide, ref high, ref radius);
            const int large = Views * Cell * Finer;
            var colour = new RenderTexture(large, large, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var facing = new RenderTexture(large, large, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            colour.Create();
            facing.Create();
            var shader = Shader.Find("Hidden/OpenWorld/FarTreeBake");
            var mats = new Material[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                mats[i] = new Material(shader);
                mats[i].SetTexture("_BaseMap", parts[i].GetTexture("_BaseMap"));
                mats[i].SetTextureScale("_BaseMap", parts[i].GetTextureScale("_BaseMap"));
                mats[i].SetColor("_BaseColor", parts[i].GetColor("_BaseColor"));
                mats[i].SetFloat("_Cutoff", parts[i].HasProperty("_Through") ? 0.35f : 0f);
            }
            DrawViews(mesh, middle, radius, colour, facing, mats);
            Color32[] c = Read(colour);
            Color32[] f = Read(facing);
            foreach (Material m in mats)
            {
                Object.DestroyImmediate(m);
            }

            Object.DestroyImmediate(colour);
            Object.DestroyImmediate(facing);
            Smaller(c, f, large, out Color32[] c1, out Color32[] f1);
            string path = gen + "/Vegetation/T_" + name;
            Texture2D baseMap = Save(c1, Views * Cell, path + "_Far_Colour.png");
            Texture2D facingMap = Save(f1, Views * Cell / 2, path + "_Far_Facing.png");
            Material paint = PaintOf(middle, wide, high, radius, baseMap, facingMap);
            Mesh card = CardOf(gen, name, middle, wide, high);
            return (card, MaterialLibrary.Save(paint, "M_" + name + "_Far"));
        }

        static void DrawViews(Mesh mesh, Vector3 middle, float radius, RenderTexture colour, RenderTexture facing, Material[] mats)
        {
            var draw = new CommandBuffer { name = "Far tree" };
            draw.SetRenderTarget(new RenderTargetIdentifier[] { colour, facing }, colour);
            draw.ClearRenderTarget(true, true, Color.clear);
            for (int up = 0; up < Views; up++)
            {
                for (int across = 0; across < Views; across++)
                {
                    Vector3 d = From(across, up);
                    Vector3 x = Vector3.Cross(Vector3.up, d).normalized;
                    Vector3 y = Vector3.Cross(d, x);
                    var look = new MaterialPropertyBlock();
                    look.SetVector("_Middle", new Vector4(middle.x, middle.y, middle.z, radius));
                    look.SetVector("_AxisX", x);
                    look.SetVector("_AxisY", y);
                    look.SetVector("_AxisD", d);
                    look.SetVector("_Cell", new Vector4(across, up, 1f, 1f) / Views);
                    for (int i = 0; i < mats.Length; i++)
                    {
                        draw.DrawMesh(mesh, Matrix4x4.identity, mats[i], Mathf.Min(i, mesh.subMeshCount - 1), 0, look);
                    }
                }
            }

            Graphics.ExecuteCommandBuffer(draw);
            draw.Release();
        }

        static Mesh CardOf(string gen, string name, Vector3 middle, float wide, float high)
        {
            var card = new Mesh { name = "SM_" + name + "_Far" };
            card.vertices = new[] { middle, middle, middle, middle };
            card.uv = new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) };
            card.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            card.bounds = new Bounds(middle, new Vector3(wide, high, wide) * 2f);
            AssetDatabase.CreateAsset(card, gen + "/Vegetation/" + card.name + ".asset");
            return card;
        }

        static void MeasureTree(Mesh mesh, Vector3 middle, ref float wide, ref float high, ref float radius)
        {
            foreach (Vector3 v in mesh.vertices)
            {
                Vector3 p = v - middle;
                float r = p.x * p.x + p.z * p.z;
                wide = Mathf.Max(wide, r);
                high = Mathf.Max(high, Mathf.Abs(p.y));
                radius = Mathf.Max(radius, r + p.y * p.y);
            }
            wide = Mathf.Sqrt(wide);
            radius = Mathf.Sqrt(radius) * 1.01f;
        }

        static Material PaintOf(Vector3 middle, float wide, float high, float radius, Texture2D baseMap, Texture2D facingMap)
        {
            var paint = new Material(MaterialLibrary.Load<Shader>("Packages/com.tonysebastian.openworld/Shaders/FarTree.shader"))
            {
                enableInstancing = true,
            };
            paint.SetTexture("_BaseMap", baseMap);
            paint.SetTexture("_FacingMap", facingMap);
            paint.SetVector("_Ball", new Vector4(middle.x, middle.y, middle.z, radius));
            paint.SetVector("_Reach", new Vector4(wide * 1.02f, high * 1.02f, Views, 0f));
            return paint;
        }

        static Color32[] Read(RenderTexture from)
        {
            RenderTexture.active = from;
            var t = new Texture2D(from.width, from.height, TextureFormat.RGBA32, false, !from.sRGB);
            t.ReadPixels(new Rect(0, 0, from.width, from.height), 0, 0);
            RenderTexture.active = null;
            Color32[] all = t.GetPixels32();
            Object.DestroyImmediate(t);
            return all;
        }

        static Texture2D Save(Color32[] all, int side, string path)
        {
            var t = new Texture2D(side, side, TextureFormat.RGBA32, false);
            t.SetPixels32(all);
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return MaterialLibrary.Load<Texture2D>(path);
        }

        // Each view by itself: made smaller with the holes left out of the sums, darker in the depths of the crown (what the sky does not reach), and the holes
        // filled with the colour of the leaves about them, so that nothing dark or grey shows at the edges.
        static void Smaller(Color32[] c, Color32[] f, int large, out Color32[] colour, out Color32[] facing)
        {
            var c1 = new Color32[Whole * Whole];
            var f1 = new Color32[Whole * Whole / 4];
            Parallel.For(0, Views * Views, view => ShrinkView(view, large, c, f, c1, f1));
            colour = c1;
            facing = f1;
        }

        static void ShrinkView(int view, int large, Color32[] c, Color32[] f, Color32[] c1, Color32[] f1) =>
            new OneView(view, large, c, f, c1, f1).Run();
    }
}
