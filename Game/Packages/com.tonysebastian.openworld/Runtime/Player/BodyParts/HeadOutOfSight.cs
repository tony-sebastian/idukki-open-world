using UnityEngine;
using UnityEngine.Rendering;

namespace OpenWorld.Player
{
    /// <summary>
    /// The head and everything on it (hair, eyes, teeth) shrinks to a point at the neck when the view is from inside it. Nothing animates a bone's size, so
    /// it is put back by hand. His shadow keeps its head.
    /// </summary>
    sealed class HeadOutOfSight
    {
        const float Gone = 0.0001f;

        readonly Transform _body;
        readonly Transform _head;
        GameObject _shade;

        public HeadOutOfSight(Animator body)
        {
            _body = body.transform;
            _head = body.isHuman ? body.GetBoneTransform(HumanBodyBones.Head) : null;
        }

        /// <param name="gone">The head is taken away.</param>
        /// <param name="shade">Something in its place casts its shadow.</param>
        public void Show(bool gone, bool shade)
        {
            if (!_head)
            {
                return;
            }

            _head.localScale = gone ? Vector3.one * Gone : Vector3.one;
            if (shade && !_shade)
            {
                MakeShade();
            }

            if (!_shade)
            {
                return;
            }

            _shade.SetActive(shade);
            _shade.transform.SetPositionAndRotation(_head.position + _body.up * 0.10f + _body.forward * 0.02f, _body.rotation);
        }

        void MakeShade()
        {
            _shade = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(_shade.GetComponent<Collider>());
            _shade.name = "Head Shadow";
            _shade.transform.SetParent(_head.parent, false);
            _shade.transform.localScale = new Vector3(0.17f, 0.25f, 0.21f);
            _shade.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }
    }
}
