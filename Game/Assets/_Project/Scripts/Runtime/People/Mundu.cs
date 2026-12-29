using Idukki.Controls;
using Idukki.Player;
using UnityEngine;

namespace Idukki.People
{
    /// <summary>
    /// What a man has on, and how he wears his mundu. Let down, which is how he goes about: to the ankle, the tail of the shirt outside.
    /// Folded up (madakki kuthu): the lower half lifted and tucked at the front over the shirt. Both are the same cloth; the shirt too is
    /// there twice, tucked and worn out, because cloth that moves starts from one shape. Under the clothes his body is whole, in parts
    /// that are not drawn while cloth covers them: so shirt and mundu can be taken off and show a chest, a boxer and legs.
    /// </summary>
    public sealed class Mundu : MonoBehaviour
    {
        [SerializeField] SkinnedMeshRenderer _up, _down, _shirt, _tucked, _legs; [SerializeField] SkinnedMeshRenderer[] _hips = new SkinnedMeshRenderer[0], _chest = new SkinnedMeshRenderer[0];
        [SerializeField] bool _folded, _mundu = true, _shirtOn = true; [SerializeField] PlayerWalker _walker;

        public bool Folded => _folded;
        public bool HasMundu => _mundu;
        public bool HasShirt => _shirtOn;

        /// <param name="shirt">The shirt as it hangs outside a mundu let down.</param><param name="tucked">The same shirt as it lies under a mundu folded up.</param>
        /// <param name="legs">Knee and shin.</param><param name="hips">Boxer and thighs.</param><param name="chest">What the shirt covers.</param>
        public void Configure(SkinnedMeshRenderer up, SkinnedMeshRenderer down, SkinnedMeshRenderer shirt, SkinnedMeshRenderer tucked, SkinnedMeshRenderer legs, SkinnedMeshRenderer[] hips, SkinnedMeshRenderer[] chest)
        {
            _up = up; _down = down; _shirt = shirt; _tucked = tucked; _legs = legs; _hips = hips; _chest = chest; Wear(false);
        }

        /// <summary>The player's own: the key folds it up and lets it down.</summary>
        public void BelongTo(PlayerWalker walker) => _walker = walker;

        public void Wear(bool folded) { _folded = folded; Show(); }

        /// <summary>Takes the mundu or the shirt off, or puts it on again.</summary>
        public void Have(bool mundu, bool shirt) { _mundu = mundu; _shirtOn = shirt; Show(); }

        void Show()
        {
            bool up = _mundu && _folded, down = _mundu && !_folded;
            if (_up) _up.gameObject.SetActive(up); if (_down) _down.gameObject.SetActive(down);
            if (_legs) _legs.gameObject.SetActive(!down);          // under a mundu at the ankle the legs are not drawn: a knee would come through the cloth at every step
            foreach (SkinnedMeshRenderer r in _hips) if (r) r.gameObject.SetActive(!_mundu);
            // Without a mundu the shirt hangs as it does over one let down.
            if (_shirt) _shirt.gameObject.SetActive(_shirtOn && !up); if (_tucked) _tucked.gameObject.SetActive(_shirtOn && up);
            foreach (SkinnedMeshRenderer r in _chest) if (r) r.gameObject.SetActive(!_shirtOn);
        }

        void Update()
        {
            if (!_walker || !_mundu) return;
            // He walks with it let down and folds it up to run, jump, climb or swim (owner, 2026-12-30): nobody runs in a mundu at the ankle.
            // The movement of the hands that does the folding (left leg lifted back, cloth to the hand, tucked at the front, a small hop into
            // the run) is backlog N4; until it exists the mundu is simply folded at that moment. It is never let down by itself.
            if (!_folded && (_walker.Running || _walker.Now != Doing.Walking)) { Wear(true); return; }
            if (GameControls.Instance != null && GameControls.Instance.Mundu.WasPressedThisFrame() && _walker.Now == Doing.Walking && !_walker.Running) Wear(!_folded);
        }
    }
}
