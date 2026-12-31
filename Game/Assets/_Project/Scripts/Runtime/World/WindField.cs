using UnityEngine;

namespace Idukki.World
{
    /// <summary>
    /// The wind at a place, for things that are not drawn by a shader: the same three patterns, to the number, as
    /// Art/Shaders/IdukkiWind.hlsl, so the gust that bends the grass round a man is the gust that takes his shirt.
    /// </summary>
    public static class WindField
    {
        static readonly Vector2 Along = new Vector2(0.87f, 0.49f);
        static readonly Vector2 Across = new Vector2(-0.49f, 0.87f);

        static float Frac(float x) => x - Mathf.Floor(x);

        static float Dice(float x, float y)
        {
            float qx = Frac(x * 0.1031f);
            float qy = Frac(y * 0.1031f);
            float qz = Frac(x * 0.1031f);
            float d = qx * (qy + 33.33f) + qy * (qz + 33.33f) + qz * (qx + 33.33f);
            qx += d;
            qy += d;
            qz += d;
            return Frac((qx + qy) * qz);
        }

        static float Pattern(float x, float y)
        {
            float ix = Mathf.Floor(x);
            float iy = Mathf.Floor(y);
            float fx = x - ix;
            float fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            return Mathf.Lerp(
                Mathf.Lerp(Dice(ix, iy), Dice(ix + 1f, iy), fx),
                Mathf.Lerp(Dice(ix, iy + 1f), Dice(ix + 1f, iy + 1f), fx),
                fy
            );
        }

        /// <summary>Which way and how hard it pushes at a place (x and z, about 0 to 1 on a breezy day, more in a downpour), and in y how much things
        /// tremble.</summary>
        public static Vector3 At(Vector3 place)
        {
            float t = Time.timeSinceLevelLoad;
            float px = place.x * Along.x + place.z * Along.y;
            float py = place.x * Across.x + place.z * Across.y;
            float gust = Pattern(px * 0.032f - t * 0.33f, py * 0.075f);
            float slant = Pattern((px * 0.82f + py * 0.57f) * 0.16f - t * 1.1f, (py * 0.82f - px * 0.57f) * 0.16f);
            float swirl = Pattern((-px * 0.90f + py * 0.44f) * 0.55f - t * 2.4f, (-py * 0.90f - px * 0.44f) * 0.55f);
            gust *= gust;
            float lean = gust * 0.80f + slant * (0.12f + 0.35f * gust) + (swirl - 0.5f) * (0.10f + 0.25f * gust);
            float side = (slant - 0.5f) * 0.30f + (swirl - 0.5f) * 0.28f * (0.3f + gust);
            float strength = Weather.Instance ? Weather.Instance.Wind : 1f;
            Vector2 push = (Along * lean + Across * side) * strength;
            return new Vector3(push.x, (0.25f + gust + swirl * 0.3f) * strength, push.y);
        }
    }
}
