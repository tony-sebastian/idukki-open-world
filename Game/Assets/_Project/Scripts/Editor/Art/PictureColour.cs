using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.Art
{
    /// <summary>What a picture looks like as a whole.</summary>
    public static class PictureColour
    {
        const int Looks = 128; // of a picture, each way: enough for its mean colour

        static readonly Dictionary<Texture, Color[]> Seen = new Dictionary<Texture, Color[]>();

        /// <summary>The tint with which a picture is, on the whole, of this colour in daylight.</summary>
        public static Color TintFor(Texture picture, Color seen)
        {
            Color mean = Mean(picture, new Rect(0f, 0f, 1f, 1f));
            Color wanted = seen.linear;
            return new Color(wanted.r / mean.r, wanted.g / mean.g, wanted.b / mean.b).gamma;
        }

        /// <summary>The mean colour of a part of a picture, in light, not in the numbers of the file.</summary>
        public static Color Mean(Texture picture, Rect of)
        {
            Color[] seen = Look(picture);
            int x0 = At(of.xMin);
            int x1 = Mathf.Max(x0 + 1, At(of.xMax));
            int y0 = At(of.yMin);
            int y1 = Mathf.Max(y0 + 1, At(of.yMax));
            Color sum = Color.clear;
            for (int y = y0; y < y1; y++)
            {
                for (int x = x0; x < x1; x++)
                {
                    sum += seen[y * Looks + x];
                }
            }

            return sum / ((x1 - x0) * (y1 - y0));
        }

        static int At(float share) => Mathf.Clamp(Mathf.RoundToInt(share * Looks), 0, Looks - 1);

        static Color[] Look(Texture picture)
        {
            if (Seen.TryGetValue(picture, out Color[] seen))
            {
                return seen;
            }

            var whole = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            whole.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(picture)));
            seen = Enumerable.Range(0, Looks * Looks).Select(i => Spot(whole, i % Looks, i / Looks)).ToArray();
            Object.DestroyImmediate(whole);
            Seen[picture] = seen;
            return seen;
        }

        static Color Spot(Texture2D picture, int x, int y)
        {
            int wide = Mathf.Max(1, picture.width / Looks);
            int high = Mathf.Max(1, picture.height / Looks);
            Color sum = Color.clear;
            const int Each = 4;
            for (int k = 0; k < Each * Each; k++)
            {
                sum += picture.GetPixel(x * wide + k % Each * wide / Each, y * high + k / Each * high / Each).linear;
            }

            return sum / (Each * Each);
        }
    }
}
