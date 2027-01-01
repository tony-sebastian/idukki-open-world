using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.Art
{
    /// <summary>Soft creases and threads laid over anything of cloth (Tools/assets/make_cloth.py), as large as they really are on every garment.</summary>
    public static class WornCloth
    {
        /// <summary>
        /// No shine of the sky on it. Unity's material does not turn the facing of a cloth round for its inner side, takes that for the flattest of looks and
        /// lays the sky over it: the inside of a kaili was a grey film in every full step (P-0103).
        /// </summary>
        public static void Matt(Material cloth)
        {
            cloth.SetFloat("_WorkflowMode", 0f);
            cloth.EnableKeyword("_SPECULAR_SETUP");
            cloth.SetColor("_SpecColor", Color.black);
            cloth.SetFloat("_Smoothness", 0f);
        }

        const float Metres = 0.6f; // of cloth in the picture, as make_cloth.py says

        static readonly int s_bumps = Shader.PropertyToID("_DetailNormalMap");
        static readonly int s_howStrong = Shader.PropertyToID("_DetailNormalMapScale");

        public static Texture2D Picture => MaterialLibrary.Load<Texture2D>(MaterialLibrary.Own + "Cloth/T_Cloth_Normal.png");

        /// <param name="picturesAMetre">How often the cloth's own picture goes into a metre, across and up (<see cref="PicturesAMetre"/>).</param>
        /// <param name="worn">1: crumpled; 0.45: cotton that is worn all day; less where the cloth's own picture has folds already.</param>
        public static Material Creased(Material cloth, Vector2 picturesAMetre, float worn)
        {
            cloth.SetTexture(s_bumps, Picture);
            cloth.SetTextureScale("_DetailAlbedoMap", new Vector2(1f / (picturesAMetre.x * Metres), 1f / (picturesAMetre.y * Metres)));
            cloth.SetFloat(s_howStrong, worn);
            cloth.EnableKeyword("_DETAIL_MULX2");
            EditorUtility.SetDirty(cloth);
            return cloth;
        }

        /// <summary>
        /// How closely a shape's picture lies on it: the middle value over its area, for a garment cut from flat pieces has a few corners
        /// where the picture is drawn out to nothing, and those would spoil a mean.
        /// </summary>
        public static Vector2 PicturesAMetre(Mesh mesh, int part)
        {
            Vector3[] at = mesh.vertices;
            Vector2[] on = mesh.uv;
            int[] corners = mesh.GetTriangles(part);
            var across = new List<(float Metres, float Area)>();
            var up = new List<(float Metres, float Area)>();
            for (int i = 0; i < corners.Length; i += 3)
            {
                Vector3 a = at[corners[i + 1]] - at[corners[i]];
                Vector3 b = at[corners[i + 2]] - at[corners[i]];
                Vector2 s = on[corners[i + 1]] - on[corners[i]];
                Vector2 t = on[corners[i + 2]] - on[corners[i]];
                float turn = s.x * t.y - s.y * t.x;
                if (Mathf.Abs(turn) < 1e-12f)
                {
                    continue;
                }

                float area = Vector3.Cross(a, b).magnitude;
                across.Add((((a * t.y - b * s.y) / turn).magnitude, area)); // metres for one whole picture
                up.Add((((b * s.x - a * t.x) / turn).magnitude, area));
            }

            return across.Count > 0 ? new Vector2(1f / Middle(across), 1f / Middle(up)) : Vector2.one;
        }

        static float Middle(List<(float Metres, float Area)> all)
        {
            all.Sort((a, b) => a.Metres.CompareTo(b.Metres));
            float half = 0.5f * all.Sum(one => one.Area);
            foreach ((float metres, float area) in all)
            {
                half -= area;
                if (half <= 0f)
                {
                    return metres;
                }
            }

            return all[^1].Metres;
        }
    }
}
