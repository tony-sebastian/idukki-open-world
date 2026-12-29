using UnityEngine;

namespace Idukki.People
{
    /// <summary>
    /// A face that is alive: it blinks, now and then twice running, its mouth moves while he speaks, and it shows when he is glad or afraid. Only close by, where it can be seen; the shapes are
    /// "Blink", "Speak", "Smile" and "Frown" of the body (Tools/blender/face_keys.py). Without them nothing happens.
    /// </summary>
    public sealed class Face : MonoBehaviour
    {
        const float SeenWithin = 14f;
        [SerializeField] SkinnedMeshRenderer _skin; int _blink = -1, _speak = -1, _smile = -1, _frown = -1; float _next, _lid, _mouth, _glad, _dark, _look; bool _closing, _near; uint _dice;

        /// <summary>How far the eyes are shut, 0 to 1; how far the mouth is open.</summary>
        public float Lids => _lid;
        public float Mouth => _mouth;
        public bool Speaks { get; set; }
        /// <summary>-1 afraid or angry, 0 at rest, 1 friendly.</summary>
        public float Mood { get; set; }
        public bool Whole => _blink >= 0;

        void Awake()
        {
            _dice = (uint)GetEntityId().GetHashCode() * 2654435761u | 1u; if (!_skin) foreach (SkinnedMeshRenderer r in GetComponentsInChildren<SkinnedMeshRenderer>()) if (r.name.StartsWith("Head")) _skin = r;          // a head of its own, where the body has one
            if (!_skin) foreach (SkinnedMeshRenderer r in GetComponentsInChildren<SkinnedMeshRenderer>()) if (r.name.StartsWith("Body")) _skin = r; if (!_skin) return;
            Mesh m = _skin.sharedMesh; for (int i = 0; i < m.blendShapeCount; i++) { string n = m.GetBlendShapeName(i); if (n.EndsWith("Blink")) _blink = i; else if (n.EndsWith("Speak")) _speak = i; else if (n.EndsWith("Smile")) _smile = i; else if (n.EndsWith("Frown")) _frown = i; } _next = 1f + Dice() * 4f;
        }

        float Dice() { _dice ^= _dice << 13; _dice ^= _dice >> 17; _dice ^= _dice << 5; return (_dice & 0xFFFFFF) / 16777216f; }

        void LateUpdate()
        {
            if (_blink < 0) return; float dt = Time.deltaTime; if ((_look -= dt) <= 0f) { _look = 0.5f; Camera eye = Camera.main; bool near = eye && _skin.isVisible && (eye.transform.position - transform.position).sqrMagnitude < SeenWithin * SeenWithin; if (near != _near) { _near = near; if (!near) { _lid = _mouth = _glad = _dark = 0f; Set(); } } } if (!_near) return;
            // Shut in 70 thousandths of a second, open again in twice that; every two to six seconds, one time in six twice.
            if ((_next -= dt) <= 0f && !_closing) { _closing = true; _next = Dice() < 0.17f ? 0.28f : 2f + 4f * Dice(); } if (_closing) { _lid += dt / 0.07f; if (_lid >= 1f) { _lid = 1f; _closing = false; } } else _lid = Mathf.Max(0f, _lid - dt / 0.14f);
            // Syllables: four or five a second, uneven, with short stops.
            float t = Time.time, open = Speaks ? Mathf.Clamp01(Mathf.Abs(Mathf.Sin(t * 13.5f + Mathf.PerlinNoise(t * 3f, 2.1f) * 5f)) * Mathf.Clamp01(Mathf.PerlinNoise(t * 1.7f, 9.3f) * 3f - 0.6f)) : 0f; _mouth = Mathf.Lerp(_mouth, open, 1f - Mathf.Exp(-22f * dt));
            _glad = Mathf.MoveTowards(_glad, Mathf.Clamp01(Mood), dt * 2.5f); _dark = Mathf.MoveTowards(_dark, Mathf.Clamp01(-Mood), dt * 4f); Set();
        }

        void Set() { _skin.SetBlendShapeWeight(_blink, _lid * 100f); if (_speak >= 0) _skin.SetBlendShapeWeight(_speak, _mouth * 80f); if (_smile >= 0) _skin.SetBlendShapeWeight(_smile, _glad * 70f); if (_frown >= 0) _skin.SetBlendShapeWeight(_frown, _dark * 100f); }
    }
}
