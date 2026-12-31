using UnityEngine;

namespace Idukki.World
{
    /// <summary>One radial gate of a spillway. The first always lets a little water through; the others are raised one after another when it rains long enough, and let down again once it is dry.</summary>
    public sealed class DamGate : MonoBehaviour
    {
        const float DegreesPerSecond = 0.55f,
            Raised = 7f;

        [SerializeField]
        int _turn;

        [SerializeField]
        Vector3 _axle = Vector3.right;

        [SerializeField]
        GameObject _spill;
        float _open;
        bool _started;
        float? _told;

        /// <summary>How far open it is, 0 shut to 1.</summary>
        public float Open => _open / Raised;

        /// <summary>Whether water runs under it.</summary>
        public bool Spills => _spill && _spill.activeSelf;

        public void Configure(int turn, Vector3 axle, GameObject spill)
        {
            _turn = turn;
            _axle = axle;
            _spill = spill;
            Set(turn == 0 ? Raised : 0f);
        }

        /// <summary>Opens or shuts it by hand (the story, a test); null leaves it to the weather again.</summary>
        public void Tell(float? open) => _told = open;

        void Set(float degrees)
        {
            _open = degrees;
            transform.localRotation = Quaternion.AngleAxis(-degrees, _axle);
            if (_spill && _spill.activeSelf != degrees > 0.8f)
            {
                _spill.SetActive(degrees > 0.8f);
            }
        }

        void Update()
        {
            float rain = Weather.Instance ? Weather.Instance.Raining * Weather.Instance.Wet : 0f,
                want =
                    _told
                    ?? (
                        _turn == 0 ? 1f
                        : rain > 0.18f * _turn + 0.12f ? 1f
                        : 0f
                    );
            if (!_started)
            {
                _started = true;
                Set(want * Raised);
                return;
            }
            float to = Mathf.MoveTowards(_open, want * Raised, DegreesPerSecond * Time.deltaTime);
            if (to != _open)
            {
                Set(to);
            }
        }
    }
}
