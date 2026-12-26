using UnityEngine;

namespace Idukki.Cameras
{
    /// <summary>Third-person chase camera that stays above the terrain.</summary>
    public sealed class FollowCamera : MonoBehaviour
    {
        [SerializeField] Transform _target;
        [SerializeField] float _distance = 8.5f, _height = 3.4f, _smoothing = 4f;

        public void SetTarget(Transform target) => _target = target;

        void LateUpdate()
        {
            if (!_target) return;
            Vector3 flatForward = _target.forward; flatForward.y = 0f; flatForward.Normalize();
            Vector3 wanted = _target.position - flatForward * _distance + Vector3.up * _height;
            Terrain terrain = Terrain.activeTerrain;
            if (terrain) wanted.y = Mathf.Max(wanted.y, terrain.SampleHeight(wanted) + terrain.transform.position.y + 1.2f);
            transform.position = Vector3.Lerp(transform.position, wanted, 1f - Mathf.Exp(-_smoothing * Time.deltaTime));
            transform.LookAt(_target.position + Vector3.up * 1.2f);
        }
    }
}
