using UnityEngine;

namespace OpenWorld.People
{
    /// <summary>Somebody riding in a bus: sits where he was put, a child of the vehicle, some of them talking. Not drawn from far off; nobody can speak to him
    /// there.</summary>
    [RequireComponent(typeof(Animator))]
    public sealed class SeatedPassenger : MonoBehaviour
    {
        /// <summary>How high the clip Sit has the seat over the feet.</summary>
        public const float SitsAt = 0.46f;
        const float SeenWithin = 70f;

        [SerializeField]
        int _seed;
        Animator _animator;
        Renderer[] _drawn;
        float _look;
        bool _shown = true;

        public void Configure(int seed)
        {
            _seed = seed;
            transform.localPosition += Vector3.down * (SitsAt * transform.localScale.y);
        }

        void Awake()
        {
            _animator = GetComponent<Animator>();
            _animator.cullingMode = AnimatorCullingMode.CullCompletely;
            _drawn = GetComponentsInChildren<Renderer>();
        }

        void OnEnable() => _animator.Play(_seed % 3 == 1 ? "SitTalk" : "Sit", 0, _seed * 0.23f % 1f);

        void Update()
        {
            if ((_look -= Time.deltaTime) > 0f)
            {
                return;
            }

            _look = 0.4f + _seed * 0.01f;
            Camera eye = Camera.main;
            bool near = !eye || (eye.transform.position - transform.position).sqrMagnitude < SeenWithin * SeenWithin;
            if (near == _shown)
            {
                return;
            }

            _shown = near;
            _animator.enabled = near;
            foreach (Renderer r in _drawn)
            {
                r.enabled = near;
            }
        }
    }
}
