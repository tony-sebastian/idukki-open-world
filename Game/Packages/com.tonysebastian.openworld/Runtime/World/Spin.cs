using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>Something that turns by itself about its own upright, such as a ceiling fan; only while it is seen.</summary>
    public sealed class Spin : MonoBehaviour
    {
        [SerializeField]
        float _turnsPerSecond = 2.4f;
        Renderer _seen;

        public void Configure(float turnsPerSecond) => _turnsPerSecond = turnsPerSecond;

        void Awake() => _seen = GetComponentInChildren<Renderer>();

        void Update()
        {
            if (!_seen || _seen.isVisible)
            {
                transform.Rotate(0f, _turnsPerSecond * 360f * Time.deltaTime, 0f, Space.Self);
            }
        }
    }
}
