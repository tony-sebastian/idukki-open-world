using System;
using Idukki.Player;
using UnityEngine;

namespace Idukki.World
{
    /// <summary>
    /// A door that turns does not push him about (the owner, 2027-01-02): while it turns, and after it as long as he stands in its leaf, the two do not touch.
    /// </summary>
    sealed class LeafBeforeHim
    {
        readonly Collider[] _leaf;
        readonly Collider[] _near = new Collider[16];
        CharacterController _gives;

        public LeafBeforeHim(Transform door) => _leaf = door.GetComponentsInChildren<Collider>();

        /// <summary>A moment more.</summary>
        /// <param name="turns">The door is moving.</param>
        public void Step(bool turns)
        {
            if (turns && !_gives && PlayerSession.Instance)
            {
                Touch(PlayerSession.Instance.GetComponent<CharacterController>(), false);
            }
            else if (!turns && _gives && !StandsInIt(_gives))
            {
                Touch(_gives, true);
            }
        }

        void Touch(CharacterController he, bool touches)
        {
            foreach (Collider part in _leaf)
            {
                Physics.IgnoreCollision(part, he, !touches);
            }

            _gives = touches ? null : he;
        }

        bool StandsInIt(CharacterController he)
        {
            Vector3 middle = he.transform.TransformPoint(he.center);
            Vector3 half = Vector3.up * Mathf.Max(0f, he.height * 0.5f - he.radius);
            int n = Physics.OverlapCapsuleNonAlloc(
                middle - half,
                middle + half,
                he.radius + he.skinWidth,
                _near,
                ~0,
                QueryTriggerInteraction.Ignore
            );
            return Array.Exists(_leaf, part => Array.IndexOf(_near, part, 0, n) >= 0);
        }
    }
}
