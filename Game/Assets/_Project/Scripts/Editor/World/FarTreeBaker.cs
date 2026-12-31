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
    /// card that shows them (Art/Shaders/IdukkiFarTree.shader).
    /// Nothing of the light is in the pictures, so a far hill is lit by the same sun as the trees one stands under. From the owner's video of 2026-12-29
    /// (owner-videos.md, number 7).
    /// </summary>
    public static class FarTreeBaker
    {
        public const int Views = 16;
        public const int Cell = 128;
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
            const int large = Views * Cell * Finer;
            var colour = new RenderTexture(large, large, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var facing = new RenderTexture(large, large, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            colour.Create();
            facing.Create();
            var shader = Shader.Find("Hidden/Idukki/FarTreeBake");
            var mats = new Material[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                mats[i] = new Material(shader);
                mats[i].SetTexture("_BaseMap", parts[i].GetTexture("_BaseMap"));
                mats[i].SetTextureScale("_BaseMap", parts[i].GetTextureScale("_BaseMap"));
                mats[i].SetColor("_BaseColor", parts[i].GetColor("_BaseColor"));
                mats[i].SetFloat("_Cutoff", parts[i].HasProperty("_Through") ? 0.35f : 0f);
            }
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
            var paint = new Material(MaterialLibrary.Load<Shader>("Assets/_Project/Art/Shaders/IdukkiFarTree.shader"))
            {
                enableInstancing = true,
            };
            paint.SetTexture("_BaseMap", baseMap);
            paint.SetTexture("_FacingMap", facingMap);
            paint.SetVector("_Ball", new Vector4(middle.x, middle.y, middle.z, radius));
            paint.SetVector("_Reach", new Vector4(wide * 1.02f, high * 1.02f, Views, 0f));
            var card = new Mesh { name = "SM_" + name + "_Far" };
            card.vertices = new[] { middle, middle, middle, middle };
            card.uv = new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) };
            card.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            card.bounds = new Bounds(middle, new Vector3(wide, high, wide) * 2f);
            AssetDatabase.CreateAsset(card, gen + "/Vegetation/" + card.name + ".asset");
            return (card, MaterialLibrary.Save(paint, "M_" + name + "_Far"));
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
            const int whole = Views * Cell;
            var c1 = new Color32[whole * whole];
            var f1 = new Color32[whole * whole / 4];
            Parallel.For(0, Views * Views, view =>
            {
                int x0 = view % Views * Cell;
                int y0 = view / Views * Cell;
                int steps = 0;
                while (1 << steps < Cell)
                {
                    steps++;
                }

                var level = new float[steps + 1][]; // each point: red, green, blue, facing x y z, depth, cover
                level[0] = new float[Cell * Cell * 8];
                for (int y = 0; y < Cell; y++)
                {
                    for (int x = 0; x < Cell; x++)
                    {
                        int at = (y * Cell + x) * 8;
                        float[] sum = level[0];
                        for (int k = 0; k < Finer * Finer; k++)
                        {
                            int from = ((y0 + y) * Finer + k / Finer) * large + (x0 + x) * Finer + k % Finer;
                            Color32 p = c[from];
                            if (p.a < 128)
                            {
                                continue;
                            }

                            Color32 q = f[from];
                            sum[at] += p.r;
                            sum[at + 1] += p.g;
                            sum[at + 2] += p.b;
                            sum[at + 3] += q.r;
                            sum[at + 4] += q.g;
                            sum[at + 5] += q.b;
                            sum[at + 6] += q.a;
                            sum[at + 7] += 1f;
                        }
                    }
                }

                for (int s = 1; s <= steps; s++)
                {
                    int n = Cell >> s;
                    level[s] = new float[n * n * 8];
                    for (int y = 0; y < n * 2; y++)
                    {
                        for (int x = 0; x < n * 2; x++)
                        {
                            for (int k = 0; k < 8; k++)
                            {
                                level[s][((y >> 1) * n + (x >> 1)) * 8 + k] += level[s - 1][(y * n * 2 + x) * 8 + k];
                            }
                        }
                    }
                }
                float About(int s, float x, float y, int k) // the mean of what is there, smoothly between the points of a coarser step
                {
                    int n = Cell >> s;
                    float u = Mathf.Clamp((x + 0.5f) / (1 << s) - 0.5f, 0f, n - 1f);
                    float v = Mathf.Clamp((y + 0.5f) / (1 << s) - 0.5f, 0f, n - 1f);
                    int i = (int)u;
                    int j = (int)v;
                    int i1 = Mathf.Min(i + 1, n - 1);
                    int j1 = Mathf.Min(j + 1, n - 1);
                    u -= i;
                    v -= j;
                    float[] l = level[s];
                    float Mix(int q) =>
                        Mathf.Lerp(
                            Mathf.Lerp(l[(j * n + i) * 8 + q], l[(j * n + i1) * 8 + q], u),
                            Mathf.Lerp(l[(j1 * n + i) * 8 + q], l[(j1 * n + i1) * 8 + q], u),
                            v
                        );
                    float cover = Mix(7);
                    return cover > 0f ? Mix(k) / cover : -1f;
                }
                var mean = new float[7];
                for (int y = 0; y < Cell; y++)
                {
                    for (int x = 0; x < Cell; x++)
                    {
                        int at = (y * Cell + x) * 8;
                        float cover = level[0][at + 7];
                        float shade = 1f;
                        int s = 0;
                        if (cover > 0f)
                        {
                            for (int k = 0; k < 7; k++)
                            {
                                mean[k] = level[0][at + k] / cover;
                            }

                            float leaf = About(2, x, y, 6) - mean[6];
                            float near = About(4, x, y, 6) - mean[6];
                            float wider = About(5, x, y, 6) - mean[6];
                            float deep = Mathf.Max(near, wider * 0.8f) / 255f;
                            shade = 1.05f - 0.36f * Mathf.Clamp01(deep * 9f) - 0.30f * Mathf.Clamp01(leaf / 255f * 16f);
                        }
                        else
                        {
                            for (s = 1; s < steps && About(s, x, y, 0) < 0f; s++) { }
                            for (int k = 0; k < 7; k++)
                            {
                                mean[k] = Mathf.Max(0f, About(s, x, y, k));
                            }

                            shade = 0.85f;
                        }
                        c1[(y0 + y) * whole + x0 + x] = new Color32(
                            (byte)Mathf.Min(255f, mean[0] * shade),
                            (byte)Mathf.Min(255f, mean[1] * shade),
                            (byte)Mathf.Min(255f, mean[2] * shade),
                            (byte)(cover * 255f / (Finer * Finer))
                        );
                        if ((x & 1) == 0 && (y & 1) == 0)
                        {
                            if (level[1][((y >> 1) * (Cell / 2) + (x >> 1)) * 8 + 7] > 0f)
                            {
                                for (int k = 3; k < 7; k++)
                                {
                                    int l1 = ((y >> 1) * (Cell / 2) + (x >> 1)) * 8;
                                    mean[k] = level[1][l1 + k] / level[1][l1 + 7];
                                }
                            }

                            f1[(y0 + y) / 2 * (whole / 2) + (x0 + x) / 2] = new Color32(
                                (byte)mean[3],
                                (byte)mean[4],
                                (byte)mean[5],
                                (byte)mean[6]
                            );
                        }
                    }
                }
            });
            colour = c1;
            facing = f1;
        }
    }
}
