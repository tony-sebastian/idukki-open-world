using Idukki.Controls;
using Idukki.Player;
using UnityEngine;

namespace Idukki.People
{
    /// <summary>
    /// How a man wears his mundu. Folded up (madakki kuthu): the lower half lifted and tucked at the waist over the shirt, which is
    /// tucked under it. Let down: to the ankle, the tail of the shirt outside. Both are the same cloth, made by Tools/blender/garments.py.
    /// </summary>
    public sealed class Mundu : MonoBehaviour
    {
        [SerializeField] SkinnedMeshRenderer _up, _down, _shirt, _legs; [SerializeField] int _tucked = -1; [SerializeField] bool _folded = true; [SerializeField] PlayerWalker _walker;

        public bool Folded => _folded;

        public void Configure(SkinnedMeshRenderer up, SkinnedMeshRenderer down, SkinnedMeshRenderer shirt, SkinnedMeshRenderer legs)
        {
            _up = up; _down = down; _shirt = shirt; _legs = legs; _tucked = -1;
            if (shirt && shirt.sharedMesh) for (int i = 0; i < shirt.sharedMesh.blendShapeCount; i++) if (shirt.sharedMesh.GetBlendShapeName(i).EndsWith("Tucked")) _tucked = i;
            Wear(true);
        }

        /// <summary>The player's own: the key folds it up and lets it down, and he folds it up himself before anything a mundu at the ankle does not allow.</summary>
        public void BelongTo(PlayerWalker walker) => _walker = walker;

        public void Wear(bool folded)
        {
            _folded = folded; if (_up) _up.gameObject.SetActive(folded); if (_down) _down.gameObject.SetActive(!folded);
            if (_legs) _legs.gameObject.SetActive(folded);          // under a mundu at the ankle the legs are not drawn: a knee would come through the cloth at every step
            if (_shirt && _tucked >= 0) _shirt.SetBlendShapeWeight(_tucked, folded ? 100f : 0f);
        }

        void Update()
        {
            if (!_walker) return;
            // Nobody runs, climbs or swims in a mundu let down: it is folded up first.
            if (!_folded && (_walker.Running || _walker.Now != Doing.Walking)) { Wear(true); return; }
            if (GameControls.Instance != null && GameControls.Instance.Mundu.WasPressedThisFrame() && _walker.Now == Doing.Walking && !_walker.Running) Wear(!_folded);
        }
    }
}
