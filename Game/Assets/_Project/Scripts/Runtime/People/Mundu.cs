using Idukki.Controls;
using Idukki.Player;
using Idukki.Rules.Dress;
using UnityEngine;

namespace Idukki.People
{
    /// <summary>
    /// Shows what a man has on. What he wears and how is a rule (<see cref="Wearing"/>); this draws it: the mundu let down or folded up,
    /// the shirt as it hangs out or as it lies under the fold (the same cloth, there twice, because cloth that moves starts from one
    /// shape), and the parts of his body that are hidden while cloth covers them.
    /// </summary>
    public sealed class Mundu : MonoBehaviour
    {
        [SerializeField] SkinnedMeshRenderer _up;
        [SerializeField] SkinnedMeshRenderer _down;
        [SerializeField] SkinnedMeshRenderer _downBare;
        [SerializeField] SkinnedMeshRenderer _shirt;
        [SerializeField] SkinnedMeshRenderer _tucked;
        [SerializeField] SkinnedMeshRenderer _legs;
        [SerializeField] SkinnedMeshRenderer[] _hips = new SkinnedMeshRenderer[0];
        [SerializeField] SkinnedMeshRenderer _hipsUnderShirt;
        [SerializeField] SkinnedMeshRenderer[] _chest = new SkinnedMeshRenderer[0];

        // How he was dressed when he was last shown: what the scene keeps, and what the rule starts from.
        [SerializeField] bool _folded;
        [SerializeField] bool _mundu = true;
        [SerializeField] bool _shirtOn = true;
        [SerializeField] PlayerWalker _walker;

        Wearing _wearing;

        public bool Folded => Dressed.Folded;
        public bool HasMundu => Dressed.HasMundu;
        public bool HasShirt => Dressed.HasShirt;

        Wearing Dressed => _wearing ??= new Wearing(_mundu, _shirtOn, _folded);

        /// <param name="down">The mundu let down as it lies under a shirt.</param><param name="downBare">The same, whole, tied at the waist.</param>
        /// <param name="shirt">The shirt as it hangs outside a mundu let down.</param><param name="tucked">The same shirt as it lies under a mundu folded up.</param>
        /// <param name="legs">Knee and shin.</param><param name="hips">Boxer and thighs.</param><param name="hipsUnderShirt">The top of the boxer, under a shirt's tail.</param>
        /// <param name="chest">What the shirt covers.</param>
        public void Configure(
            SkinnedMeshRenderer up,
            SkinnedMeshRenderer down,
            SkinnedMeshRenderer downBare,
            SkinnedMeshRenderer shirt,
            SkinnedMeshRenderer tucked,
            SkinnedMeshRenderer legs,
            SkinnedMeshRenderer[] hips,
            SkinnedMeshRenderer hipsUnderShirt,
            SkinnedMeshRenderer[] chest)
        {
            _up = up;
            _down = down;
            _downBare = downBare;
            _hipsUnderShirt = hipsUnderShirt;
            _shirt = shirt;
            _tucked = tucked;
            _legs = legs;
            _hips = hips;
            _chest = chest;
            Wear(false);
        }

        /// <summary>The player's own: the key folds it up and lets it down.</summary>
        public void BelongTo(PlayerWalker walker) => _walker = walker;

        public void Wear(bool folded)
        {
            Dressed.Fold(folded);
            Show();
        }

        /// <summary>Takes the mundu or the shirt off, or puts it on again.</summary>
        public void Have(bool mundu, bool shirt)
        {
            Dressed.Have(mundu, shirt);
            Show();
        }

        static DressKeys Keys(GameControls controls)
        {
            return new DressKeys(controls.Mundu.WasPressedThisFrame(), controls.Shirt.WasPressedThisFrame(), controls.MunduOff.WasPressedThisFrame());
        }

        void Show()
        {
            Shown shown = Dressed.Shown;
            _folded = Dressed.Folded;
            _mundu = Dressed.HasMundu;
            _shirtOn = Dressed.HasShirt;
            Draw(_up, shown.MunduUp);
            Draw(_down, shown.MunduDown || (shown.MunduDownBare && !_downBare));          // a body made without the whole mundu wears the one it has
            Draw(_downBare, shown.MunduDownBare);
            Draw(_hipsUnderShirt, shown.HipsUnderShirt);
            Draw(_legs, shown.Legs);
            Draw(_shirt, shown.ShirtOut);
            Draw(_tucked, shown.ShirtTucked);
            foreach (SkinnedMeshRenderer part in _hips) Draw(part, shown.Hips);
            foreach (SkinnedMeshRenderer part in _chest) Draw(part, shown.Chest);
        }

        static void Draw(SkinnedMeshRenderer part, bool drawn)
        {
            if (part) part.gameObject.SetActive(drawn);
        }

        // The movement of the hands that does the folding (left leg lifted back, cloth to the hand, tucked at the front, a small hop into
        // the run) is backlog N4; until it exists the mundu is simply folded at that moment.
        void Update()
        {
            if (!_walker) return;
            GameControls controls = GameControls.Instance;
            DressKeys keys = controls == null ? default : Keys(controls);
            Wearing dressed = Dressed;
            bool folded = dressed.Folded;
            bool mundu = dressed.HasMundu;
            bool shirt = dressed.HasShirt;
            dressed.Step(_walker.Now == Doing.Walking, _walker.Running, keys);
            if (dressed.Folded != folded || dressed.HasMundu != mundu || dressed.HasShirt != shirt) Show();
        }
    }
}
