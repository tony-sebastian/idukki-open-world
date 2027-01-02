using System;
using Idukki.Controls;
using Idukki.Diagnostics;
using Idukki.Player;
using Idukki.Rules.Dress;
using Idukki.Rules.OnFoot;
using UnityEngine;

namespace Idukki.People
{
    /// <summary>
    /// Shows what a man has on. What he wears and how is a rule (<see cref="Wearing"/>); this draws it: the mundu let down or folded up,
    /// the shirt as it hangs out or as it lies under the fold, and both as they lie on his lap while he sits (each its own mesh, because
    /// cloth that moves starts from one shape). His body is whole under them; the shape that belongs to these clothes is put on it.
    /// </summary>
    public sealed class Mundu : MonoBehaviour
    {
        /// <summary>The clothes of a man, each as its own part of the figure. A part the figure does not have is left out.</summary>
        [System.Serializable]
        public struct Clothes
        {
            public SkinnedMeshRenderer MunduUp;
            public SkinnedMeshRenderer MunduUpOverShirt;
            public SkinnedMeshRenderer MunduUpSitting;
            public SkinnedMeshRenderer MunduAstride;
            public SkinnedMeshRenderer MunduDown;
            public SkinnedMeshRenderer MunduDownBare;
            public SkinnedMeshRenderer Shirt;
            public SkinnedMeshRenderer ShirtSitting;
            public SkinnedMeshRenderer ShirtTucked;
        }

        [SerializeField]
        Clothes _clothes;

        [SerializeField]
        SkinnedMeshRenderer[] _body = System.Array.Empty<SkinnedMeshRenderer>();

        // His skin without what is covered, one for each way of being dressed (UnderCloth); the first is whole. None: he is always whole.
        [SerializeField]
        Mesh[] _skin = System.Array.Empty<Mesh>();

        [SerializeField]
        SkinnedMeshRenderer _boxer;

        // How he was dressed when he was last shown: what the scene keeps, and what the rule starts from.
        [SerializeField]
        bool _folded;

        [SerializeField]
        bool _mundu = true;

        [SerializeField]
        bool _shirtOn = true;

        [SerializeField]
        PlayerWalker _walker;

        Wearing _wearing;
        PlayerBody _wearer;
        readonly NeverHalf _whole = new NeverHalf();
        bool _skinWhole;
        Shown _drawn;

        public bool Folded => Dressed.Folded;
        public bool HasMundu => Dressed.HasMundu;
        public bool HasShirt => Dressed.HasShirt;
        public bool ReadyToRide => Dressed.ReadyToRide;

        void Awake()
        {
            _wearer = GetComponent<PlayerBody>();
            if (TryGetComponent(out MunduMovement movement))
            {
                movement.Follow(Dressed);
            }
        }

        Wearing Dressed => _wearing ??= new Wearing(_mundu, _shirtOn, _folded);

        /// <param name="clothes">His clothes.</param><param name="body">What lies under them: his skin and his boxer.</param>
        public void Configure(Clothes clothes, SkinnedMeshRenderer[] body)
        {
            _clothes = clothes;
            _body = body;
            Wear(false);
        }

        /// <summary>What of him is left out under his clothes (P-0070).</summary>
        public void LeaveOut(Mesh[] skin, SkinnedMeshRenderer boxer)
        {
            _skin = skin;
            _boxer = boxer;
            Show();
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

        /// <summary>He sits down or gets up.</summary>
        public void Sit(bool sitting, bool astride = false)
        {
            Dressed.Sit(sitting, astride && _clothes.MunduAstride);
            Show();
        }

        static DressKeys Keys(GameControls controls)
        {
            return new DressKeys(
                controls.Mundu.WasPressedThisFrame(),
                controls.Shirt.WasPressedThisFrame(),
                controls.MunduOff.WasPressedThisFrame()
            );
        }

        void Show()
        {
            Shown shown = Dressed.Shown;
            _drawn = shown;
            _folded = Dressed.Folded;
            _mundu = Dressed.HasMundu;
            _shirtOn = Dressed.HasShirt;
            Draw(_clothes.MunduUp, shown.MunduUp);
            Draw(_clothes.MunduUpOverShirt, shown.MunduUpOverShirt);
            Draw(_clothes.MunduUpSitting, shown.MunduUpSitting);
            Draw(_clothes.MunduAstride, shown.MunduAstride);
            Draw(_clothes.MunduDown, shown.MunduDown);
            Draw(_clothes.MunduDownBare, shown.MunduDownBare);
            Draw(_clothes.Shirt, shown.ShirtOut);
            Draw(_clothes.ShirtSitting, shown.ShirtOutSitting);
            Draw(_clothes.ShirtTucked, shown.ShirtTucked);
            if (_skin.Length > 0)
            {
                _body[0].sharedMesh = _skin[(int)(_skinWhole ? UnderCloth.Nothing : shown.Skin)];
            }

            Draw(_boxer, !shown.BoxerLeftOut);
            foreach (SkinnedMeshRenderer part in _body)
            {
                PressIn(part, "Worn_" + shown.Under);
            }
        }

        static void PressIn(SkinnedMeshRenderer part, string shape)
        {
            Mesh mesh = part.sharedMesh;
            for (int i = 0; i < mesh.blendShapeCount; i++)
            {
                string name = mesh.GetBlendShapeName(i); // (an importer may put the mesh's own name in front)
                if (name.Contains("Worn_"))
                {
                    part.SetBlendShapeWeight(i, name.EndsWith(shape, StringComparison.Ordinal) ? 100f : 0f);
                }
            }
        }

        static void Draw(SkinnedMeshRenderer part, bool drawn)
        {
            if (part)
            {
                part.gameObject.SetActive(drawn);
            }
        }

        // What lies under his clothes is drawn only where somebody can look in there: the rule asks how high the eye is.
        void SeenFromWhereTheEyeIs()
        {
            Camera eye = Camera.main;
            if (eye)
            {
                Dressed.SeenFrom(eye.transform.position.y - transform.position.y);
            }
        }

        // A garment he wears that does not come onto the picture.
        void WatchThatHeIsWhole()
        {
            bool whole = _whole.Step(
                _body.Length > 0 && _body[0].isVisible,
                Seen(_clothes.Shirt) && Seen(_clothes.ShirtTucked) && Seen(_clothes.ShirtSitting),
                Time.deltaTime
            );
            if (whole != _skinWhole)
            {
                _skinWhole = whole;
                GameLog.Note(
                    "dress",
                    whole ? "his shirt does not come onto the picture: his skin is drawn whole" : "his shirt is there again"
                );
                Show();
            }
        }

        static bool Seen(SkinnedMeshRenderer garment) => !garment || !garment.gameObject.activeInHierarchy || garment.isVisible;

        void Update()
        {
            SeenFromWhereTheEyeIs();
            WatchThatHeIsWhole();
            if (!_walker)
            {
                Pass(0f);
                return;
            }

            GameControls controls = GameControls.Instance;
            DressKeys keys = controls == null ? default : Keys(controls);
            Wearing dressed = Dressed;
            dressed.Step(Now(_walker), keys);
            _walker.Freely = dressed.Pace(_walker.Running);
            dressed.Sit(_wearer && _wearer.SeatedAtTheWheel, _wearer && _wearer.SeatedAstride && _clothes.MunduAstride);
            Pass(Time.deltaTime);
        }

        static OnFootNow Now(PlayerWalker walker)
        {
            bool onHisFeet = walker.Now is Doing.Walking or Doing.Landing or Doing.Pushing;
            bool handsAndFeet = !onHisFeet && walker.Now is not (Doing.Jumping or Doing.Falling);
            return new OnFootNow(onHisFeet, handsAndFeet, walker.Steered, walker.Running);
        }

        /// <summary>He folds it up to get on a motorcycle.</summary>
        public void FoldToRide()
        {
            Dressed.FoldToRide();
            Show();
        }

        /// <summary>He folds it up or lets it down with his hands, where he stands.</summary>
        public void BeginToFold(bool up)
        {
            Dressed.BeginToFold(up);
            Show();
        }

        /// <summary>Time passes for what his hands are doing with it.</summary>
        public void Pass(float seconds, bool handsFree = true)
        {
            Dressed.Pass(seconds, handsFree);
            if (!Dressed.Shown.Equals(_drawn))
            {
                Show();
            }
        }
    }
}
