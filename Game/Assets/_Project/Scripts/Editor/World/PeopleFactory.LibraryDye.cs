using System.Collections.Generic;
using System.IO;
using Idukki.Editor.Art;
using UnityEditor;
using UnityEngine;
using StringComparison = System.StringComparison;

namespace Idukki.Editor.World
{
    public static partial class PeopleFactory
    {
        static Texture2D Picture(string gen, string name, int width, Color32[] pixels)
        {
            var texture = new Texture2D(width, pixels.Length / width, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            string path = $"{gen}/Characters/T_Person_{name}.png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>One of the man's own pictures at half its size (nobody inspects a passer-by's pores), as pixels.</summary>
        static Color32[] Halved(string picture, out int width)
        {
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            source.LoadImage(File.ReadAllBytes(Cast.Picture(Cast.Village, picture, "Albedo")));
            Color32[] full = source.GetPixels32();
            int size = source.width;
            Object.DestroyImmediate(source);
            width = size / 2;
            var half = new Color32[width * width];
            for (int y = 0; y < width; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int r = 0;
                    int g = 0;
                    int b = 0;
                    int a = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        Color32 c = full[(y * 2 + (k >> 1)) * size + x * 2 + (k & 1)];
                        r += c.r;
                        g += c.g;
                        b += c.b;
                        a += c.a;
                    }
                    half[y * width + x] = new Color32((byte)(r / 4), (byte)(g / 4), (byte)(b / 4), (byte)(a / 4));
                }
            }

            return half;
        }

        /// <summary>
        /// Hair gone grey. In the head's picture the hair, the stubble and the skin are one sheet: what is dark and has little colour is
        /// hair, and only the upper part of the sheet is looked at (below it lie the inside of the mouth and the eye sockets). In the
        /// pictures of the hair itself and the eyebrows everything is hair.
        /// </summary>
        static Color32[] Greyed(Color32[] pixels, int width, float grey, bool wholeSheet)
        {
            int height = pixels.Length / width;
            var result = new Color32[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 c = pixels[i];
                float r = c.r / 255f;
                float g = c.g / 255f;
                float b = c.b / 255f;
                float light = 0.3f * r + 0.59f * g + 0.11f * b;
                float colour = Mathf.Max(r, Mathf.Max(g, b)) - Mathf.Min(r, Mathf.Min(g, b));
                float hair = wholeSheet
                    ? 1f
                    : Mathf.InverseLerp(0.30f, 0.16f, light)
                        * Mathf.InverseLerp(0.22f, 0.10f, colour)
                        * (i / width > height * 0.40f ? 1f : 0f); // rows count from the bottom
                float silver = Mathf.Lerp(0.50f, 0.80f, Mathf.InverseLerp(0.02f, 0.30f, light));
                float share = hair * grey;
                result[i] = new Color32(
                    (byte)(Mathf.Lerp(r, silver, share) * 255f),
                    (byte)(Mathf.Lerp(g, silver, share) * 255f),
                    (byte)(Mathf.Lerp(b, silver * 0.98f, share) * 255f),
                    c.a
                );
            }
            return result;
        }

        /// <summary>
        /// Girth, built into his meshes so that it costs nothing while the game runs and no movement can undo it (a bone's own scale
        /// is put back by the Animator). Whatever hangs on the belly's bone is made wider and, more so, deeper about that bone,
        /// which lies at his back: so it is the front that grows. The belly hangs on the two lower bones of the spine; hips and chest follow by less. Arms,
        /// legs and head hang on
        /// other bones and keep their size. Run before he is given his height.
        /// </summary>
        static void Widen(string gen, string look, GameObject person, float girth)
        {
            if (Mathf.Abs(girth - 1f) < 0.01f)
            {
                return;
            }

            foreach (SkinnedMeshRenderer part in person.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Transform[] bones = part.bones;
                Matrix4x4[] poses = part.sharedMesh.bindposes;
                bool any = false;
                Matrix4x4 toHim = person.transform.worldToLocalMatrix * part.transform.localToWorldMatrix;
                Matrix4x4 back = toHim.inverse; // his own frame: x across, y up, z forward
                for (int b = 0; b < bones.Length; b++)
                {
                    string bone = bones[b].name;
                    float share =
                        bone.EndsWith(":Spine", StringComparison.Ordinal) || bone.EndsWith(":Spine1", StringComparison.Ordinal) ? 1f
                        : bone.EndsWith(":Hips", StringComparison.Ordinal) ? 0.6f
                        : bone.EndsWith(":Spine2", StringComparison.Ordinal) ? 0.35f
                        : 0f;
                    if (share == 0f)
                    {
                        continue;
                    }

                    float wide = 1f + (girth - 1f) * share;
                    float deep = 1f + (wide - 1f) * 1.3f;
                    Vector3 about = toHim.MultiplyPoint3x4(poses[b].inverse.MultiplyPoint3x4(Vector3.zero));
                    poses[b] =
                        poses[b]
                        * back
                        * Matrix4x4.Translate(about)
                        * Matrix4x4.Scale(new Vector3(wide, 1f, deep))
                        * Matrix4x4.Translate(-about)
                        * toHim;
                    any = true;
                }
                if (!any)
                {
                    continue;
                }

                Mesh mesh = Object.Instantiate(part.sharedMesh);
                mesh.name = $"SM_Person_{look}_{part.name}";
                mesh.bindposes = poses;
                AssetDatabase.CreateAsset(mesh, $"{gen}/Characters/{mesh.name}.asset");
                part.sharedMesh = mesh;
            }
        }

        static void DyePart(SkinnedMeshRenderer part, ManLook man, Dictionary<Material, Material> made, string look, string gen, Color dye)
        {
            Material from = part.sharedMaterial;
            if (!from)
            {
                return;
            }

            string picture = from.name.Replace($"M_{Cast.Village}_", "");
            if (picture == "Body")
            {
                part.sharedMaterial = Own(from, picture, m => m.SetColor("_BaseColor", man.Skin), made, look, gen);
            }
            else if (picture == "Head")
            {
                part.sharedMaterial = Own(
                    from,
                    picture,
                    m =>
                    {
                        m.SetColor("_BaseColor", man.Skin);
                        if (man.Grey > 0f)
                        {
                            Color32[] sheet = Halved("Head", out int width);
                            m.SetTexture("_BaseMap", Picture(gen, look + "_Head", width, Greyed(sheet, width, man.Grey, false)));
                        }
                    },
                    made,
                    look,
                    gen
                );
            }
            else
            {
                DyeHairOrClothes(part, man, made, look, gen, dye, from, picture);
            }
        }

        static void DyeHairOrClothes(
            SkinnedMeshRenderer part,
            ManLook man,
            Dictionary<Material, Material> made,
            string look,
            string gen,
            Color dye,
            Material from,
            string picture
        )
        {
            if (picture is "Hair" or "Eyebrows" && man.Grey > 0f)
            {
                part.sharedMaterial = Own(
                    from,
                    picture,
                    m =>
                    {
                        Color32[] sheet = Halved(picture, out int width);
                        m.SetTexture("_BaseMap", Picture(gen, look + "_" + picture, width, Greyed(sheet, width, man.Grey, true)));
                    },
                    made,
                    look,
                    gen
                );
            }
            else
            {
                DyeClothes(part, man, made, look, gen, dye, from, picture);
            }
        }

        static void DyeClothes(
            SkinnedMeshRenderer part,
            ManLook man,
            Dictionary<Material, Material> made,
            string look,
            string gen,
            Color dye,
            Material from,
            string picture
        )
        {
            if (picture == "Shirt")
            {
                part.sharedMaterial = Own(from, picture, m => m.SetColor("_BaseColor", (man.Shirt ?? Color.white) * dye), made, look, gen);
            }
            else if (picture is "Mundu" or "MunduTied")
            {
                part.sharedMaterial = Own(
                    from,
                    picture,
                    m =>
                    {
                        if (man.Kaili != null)
                        {
                            m.SetTexture(
                                "_BaseMap",
                                MaterialLibrary.Load<Texture2D>($"Assets/_Project/Art/Characters/Kaili/T_Kaili_{man.Kaili}.jpg")
                            );
                        }

                        m.SetColor("_BaseColor", man.Kaili != null ? dye : Color.white);
                    },
                    made,
                    look,
                    gen
                );
            }
            else if (picture == "Shoes" && !man.Shoes)
            {
                part.gameObject.SetActive(false);
            }
        }

        static Material Own(
            Material from,
            string picture,
            System.Action<Material> change,
            Dictionary<Material, Material> made,
            string look,
            string gen
        )
        {
            if (made.TryGetValue(from, out Material had))
            {
                return had;
            }

            var material = new Material(from) { name = $"M_Person_{look}_{picture}" };
            change(material);
            AssetDatabase.CreateAsset(material, $"{gen}/Characters/{material.name}.mat");
            made[from] = material;
            return material;
        }
    }
}
