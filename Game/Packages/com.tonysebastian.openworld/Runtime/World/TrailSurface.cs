using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>
    /// A piece of the off-road track: what is under a wheel at each half metre of it. Grip is a share of what dry tarmac gives; soft is how hard the ground
    /// holds a
    /// wheel back, as a share of the weight on it; wet decides whether mud or dust flies.
    /// </summary>
    public sealed class TrailSurface : MonoBehaviour
    {
        [SerializeField]
        Vector3[] _line = System.Array.Empty<Vector3>();

        [SerializeField]
        float[] _grip = System.Array.Empty<float>();

        [SerializeField]
        float[] _soft = System.Array.Empty<float>();

        [SerializeField]
        float[] _wet = System.Array.Empty<float>();

        public void Configure(Vector3[] line, float[] grip, float[] soft, float[] wet)
        {
            _line = line;
            _grip = grip;
            _soft = soft;
            _wet = wet;
        }

        /// <summary>The course of this piece, in the scene.</summary>
        public Vector3 Point(int i) => transform.TransformPoint(_line[i]);

        public int Count => _line.Length;

        public void At(Vector3 world, out float grip, out float soft, out float wet)
        {
            Vector3 p = transform.InverseTransformPoint(world);
            int best = 0;
            float near = float.MaxValue;
            for (int i = 0; i < _line.Length; i++)
            {
                float d = (_line[i].x - p.x) * (_line[i].x - p.x) + (_line[i].z - p.z) * (_line[i].z - p.z);
                if (d < near)
                {
                    near = d;
                    best = i;
                }
            }
            grip = _grip[best];
            soft = _soft[best];
            wet = _wet[best];
        }
    }
}
