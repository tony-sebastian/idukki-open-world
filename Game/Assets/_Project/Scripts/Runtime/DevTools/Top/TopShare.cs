using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.DevTools
{
    /// <summary>
    /// Counts, from the picture of what is drawn, how much is drawn of what lies outside his view. Once a second, without waiting.
    /// </summary>
    sealed class TopShare
    {
        const int Every = 4; // of the picture's points, in both directions
        const byte Full = 250;
        const byte Empty = 6;

        Vector2 _ahead;
        float _half;

        /// <summary>Share of what lies outside his view that is drawn all the same, the ground left out.</summary>
        public float Outside { get; private set; }

        /// <param name="ahead">Which way he looks over the ground, north up.</param>
        /// <param name="half">The cosine of half the angle he sees.</param>
        public void Ask(RenderTexture drawn, Vector2 ahead, float half)
        {
            _ahead = ahead;
            _half = half;
            AsyncGPUReadback.Request(drawn, 0, TextureFormat.RGBA32, Count);
        }

        void Count(AsyncGPUReadbackRequest done)
        {
            if (done.hasError)
            {
                return;
            }

            NativeArray<Color32> points = done.GetData<Color32>();
            int there = 0;
            int all = 0;
            int side = done.width;
            for (int y = 0; y < side; y += Every)
            {
                for (int x = 0; x < side; x += Every)
                {
                    var way = new Vector2(x - side * 0.5f, y - side * 0.5f);
                    if (Vector2.Dot(way, _ahead) >= _half * way.magnitude)
                    {
                        continue;
                    }

                    Color32 point = points[y * side + x];
                    all++;
                    there += point.r > Full && point.b > Full && point.g < Empty ? 0 : 1;
                }
            }

            Outside = there / (float)Mathf.Max(1, all);
        }
    }
}
