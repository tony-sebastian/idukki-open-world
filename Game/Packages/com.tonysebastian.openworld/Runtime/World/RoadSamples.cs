using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>
    /// Where the roads run: a point on the centre line of every road every two metres, at the height the road is meant to have
    /// there. Kept in the scene so that anything can ask (a check that the tarmac has no holes; later, traffic and directions).
    /// </summary>
    public sealed class RoadSamples : MonoBehaviour
    {
        [SerializeField]
        Vector3[] _points = System.Array.Empty<Vector3>();

        /// <summary>In the scene, wherever the square of the world they belong to has been put.</summary>
        public Vector3[] Points
        {
            get
            {
                if (_placed == null)
                {
                    _placed = new Vector3[_points.Length];
                    for (int i = 0; i < _points.Length; i++)
                    {
                        _placed[i] = transform.TransformPoint(_points[i]);
                    }
                }
                return _placed;
            }
        }
        Vector3[] _placed;

        public void Configure(Vector3[] points) => _points = points;
    }
}
