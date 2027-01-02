using System.Collections.Generic;
using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>The few boulders near the player that can be touched: a small set of colliders, carried along with him.</summary>
    sealed class StoneBodies
    {
        const float Touch = 20f;
        const float Moved = 1.5f;
        const int Most = 72;

        static readonly Vector3 Nowhere = Vector3.one * 1e9f;

        readonly StoneField.Stone[] _stones;
        readonly StoneField.Shape[] _shapes;
        readonly StoneGroups _groups;
        readonly Transform _under;
        readonly List<MeshCollider> _bodies = new List<MeshCollider>();
        readonly List<(float d, int stone)> _close = new List<(float d, int stone)>();
        Vector3 _asked = Nowhere;

        public StoneBodies(StoneField.Stone[] stones, StoneField.Shape[] shapes, StoneGroups groups, Transform under)
        {
            _stones = stones;
            _shapes = shapes;
            _groups = groups;
            _under = under;
        }

        public void Follow(Vector3 him)
        {
            if ((him - _asked).sqrMagnitude < Moved * Moved)
            {
                return;
            }

            _asked = him;
            _groups.Near(him, Touch, _close);
            int wanted = Mathf.Min(Most, _close.Count);
            while (_bodies.Count < wanted)
            {
                _bodies.Add(Make());
            }

            for (int k = 0; k < _bodies.Count; k++)
            {
                if (k < wanted)
                {
                    Put(_bodies[k], _stones[_close[k].stone]);
                }
                else
                {
                    _bodies[k].enabled = false;
                }
            }

            Physics.SyncTransforms();
        }

        public void Clear()
        {
            foreach (MeshCollider c in _bodies)
            {
                if (!c)
                {
                    continue;
                }

                if (Application.isPlaying)
                {
                    Object.Destroy(c.gameObject);
                }
                else
                {
                    Object.DestroyImmediate(c.gameObject);
                }
            }

            _bodies.Clear();
            _asked = Nowhere;
        }

        MeshCollider Make()
        {
            var go = new GameObject("Boulder");
            go.transform.SetParent(_under, false);
            return go.AddComponent<MeshCollider>();
        }

        void Put(MeshCollider body, StoneField.Stone s)
        {
            Mesh shape = _shapes[s.Shape].Body;
            Transform t = body.transform;
            if (body.enabled && body.sharedMesh == shape && t.localPosition == s.At)
            {
                return;
            }

            t.localPosition = s.At;
            t.localRotation = s.Turn;
            t.localScale = s.Size;
            body.sharedMesh = shape;
            body.enabled = true;
        }
    }
}
