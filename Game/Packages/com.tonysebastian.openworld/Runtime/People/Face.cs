using System;
using System.Linq;
using OpenWorld.Rules.People;
using UnityEngine;

namespace OpenWorld.People
{
    /// <summary>
    /// A face that is alive (the rule: LivingFace), shown only close by, where it can be seen. The shapes are "Blink", "Speak", "Smile" and "Frown" of the
    /// body (Tools/blender/face_keys.py). Without them nothing happens.
    /// </summary>
    public sealed class Face : MonoBehaviour
    {
        const float SeenWithin = 14f;
        const float LooksEvery = 0.5f;

        [SerializeField]
        SkinnedMeshRenderer _skin;

        LivingFace _face;
        int _blink = -1;
        int _speak = -1;
        int _smile = -1;
        int _frown = -1;
        float _look;
        bool _near;

        /// <summary>How far the eyes are shut, 0 to 1.</summary>
        public float Lids => _face.Lids;

        /// <summary>How far the mouth is open, 0 to 1.</summary>
        public float Mouth => _face.Mouth;

        public bool Speaks { get; set; }

        /// <summary>-1 afraid or angry, 0 at rest, 1 friendly.</summary>
        public float Mood { get; set; }

        public bool Whole => _blink >= 0;

        void Awake()
        {
            _face = new LivingFace(GetEntityId().GetHashCode());
            if (!_skin)
            {
                _skin = Skin("Head") ?? Skin("Body"); // a head of its own, where the body has one
            }

            enabled = _skin;
            if (!_skin)
            {
                return;
            }

            _blink = Shape("Blink");
            _speak = Shape("Speak");
            _smile = Shape("Smile");
            _frown = Shape("Frown");
            enabled = Whole;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            _look -= dt;
            if (_look <= 0f)
            {
                LookWhetherHeIsSeen();
            }

            if (!_near)
            {
                return;
            }

            float t = Time.time;
            float open = Speaks ? LivingFace.Syllables(t, Mathf.PerlinNoise(t * 3f, 2.1f), Mathf.PerlinNoise(t * 1.7f, 9.3f)) : 0f;
            _face.Step(open, Mood, dt);
            Show();
        }

        void LookWhetherHeIsSeen()
        {
            _look = LooksEvery;
            Camera eye = Camera.main;
            bool was = _near;
            _near = eye && _skin.isVisible && Vector3.Distance(eye.transform.position, transform.position) < SeenWithin;
            if (!was || _near)
            {
                return;
            }

            _face.Rest();
            Show();
        }

        SkinnedMeshRenderer Skin(string name)
        {
            return GetComponentsInChildren<SkinnedMeshRenderer>().LastOrDefault(r => r.name.StartsWith(name, StringComparison.Ordinal));
        }

        int Shape(string name)
        {
            Mesh m = _skin.sharedMesh;
            return Enumerable
                .Range(0, m.blendShapeCount)
                .Where(i => m.GetBlendShapeName(i).EndsWith(name, StringComparison.Ordinal))
                .DefaultIfEmpty(-1)
                .Last();
        }

        void Show()
        {
            Set(_blink, _face.Lids * 100f);
            Set(_speak, _face.Mouth * 80f);
            Set(_smile, _face.Glad * 70f);
            Set(_frown, _face.Afraid * 100f);
        }

        void Set(int shape, float weight)
        {
            if (shape >= 0)
            {
                _skin.SetBlendShapeWeight(shape, weight);
            }
        }
    }
}
