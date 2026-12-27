using UnityEngine;

namespace Idukki.World
{
    /// <summary>
    /// Where the roads run: a point on the centre line of every road every two metres, at the height the road is meant to have
    /// there. Kept in the scene so that anything can ask (a check that the tarmac has no holes; later, traffic and directions).
    /// </summary>
    public sealed class RoadSamples : MonoBehaviour
    {
        [SerializeField] Vector3[] _points = new Vector3[0];
        public Vector3[] Points => _points;
        public void Configure(Vector3[] points) => _points = points;
    }
}
