using UnityEngine;

namespace Idukki.Planning
{
    /// <summary>A line closed in itself on the map: the edge of the world.</summary>
    public static class Outline
    {
        /// <summary>Metres to the edge: more than nothing inside, less than nothing outside.</summary>
        public static float Inside(Vector2[] line, Vector2 p)
        {
            bool within = false;
            float near = float.MaxValue;
            for (int i = 0, j = line.Length - 1; i < line.Length; j = i++)
            {
                Vector2 a = line[i];
                Vector2 b = line[j];
                Vector2 ab = b - a;
                if (a.y > p.y != b.y > p.y && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                {
                    within = !within;
                }

                near = Mathf.Min(near, (a + ab * Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude)) - p).magnitude);
            }
            return within ? near : -near;
        }
    }
}
