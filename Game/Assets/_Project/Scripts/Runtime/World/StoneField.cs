using System;
using System.Collections.Generic;
using Idukki.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.World
{
    /// <summary>
    /// All boulders of a square of the world. A boulder is only a place, a size and a turn; the shapes are a few dozen meshes that the whole world shares
    /// and the graphics card draws many times over (StonePicture). Each used to be stored as triangles of its own: a hundred thousand of them were most of
    /// the size of the game. Only those near the player can be touched (StoneBodies).
    /// </summary>
    [ExecuteAlways, DefaultExecutionOrder(-150)]
    public sealed class StoneField : MonoBehaviour
    {
        [SerializeField]
        Stone[] _stones = Array.Empty<Stone>();

        [SerializeField]
        Shape[] _shapes = Array.Empty<Shape>();

        [SerializeField]
        Material _rock;

        StonePicture _picture;
        StoneBodies _bodies;

        public int Count => _stones.Length;

#if UNITY_EDITOR
        /// <summary>For tests and the importer's checks.</summary>
        public IReadOnlyList<Stone> Stones => _stones;
#endif

        public void Configure(Stone[] stones, Shape[] shapes, Material rock)
        {
            _stones = stones;
            _shapes = shapes;
            _rock = rock;
            Forget();
        }

        void OnEnable() => RenderPipelineManager.beginCameraRendering += Draw;

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Draw;
            Forget();
        }

        void FixedUpdate()
        {
            if (!Application.isPlaying || !PlayerSession.Instance)
            {
                return;
            }

            LayOut();
            _bodies.Follow(PlayerSession.Instance.transform.position);
        }

        // Only when it is first asked for: by then the square lies where it belongs.
        void LayOut()
        {
            if (_picture != null)
            {
                return;
            }

            var groups = new StoneGroups(_stones, transform.localToWorldMatrix);
            _picture = new StonePicture(_stones, _shapes, groups);
            _bodies = new StoneBodies(_stones, _shapes, groups, transform);
        }

        void Forget()
        {
            _bodies?.Clear();
            _picture = null;
        }

        void Draw(ScriptableRenderContext context, Camera eye)
        {
            bool looksHere = (eye.cullingMask & (1 << gameObject.layer)) != 0 && eye.cameraType != CameraType.Preview;
            if (!_rock || !looksHere)
            {
                return;
            }

            LayOut();
            _picture.Draw(eye, _rock, gameObject.layer);
        }

        [Serializable]
        public struct Stone
        {
            public Vector3 At;
            public Vector3 Size;
            public Quaternion Turn;
            public byte Shape;

            /// <summary>Large enough to be touched.</summary>
            public bool Solid;
        }

        /// <summary>One shape: near, far, and the plain body that wheels and feet meet.</summary>
        [Serializable]
        public struct Shape
        {
            public Mesh Near;
            public Mesh Far;
            public Mesh Body;
        }
    }
}
