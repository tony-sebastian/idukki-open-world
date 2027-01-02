using Idukki.People;
using Idukki.Rules.Dress;
using OpenWorld.Controls;
using OpenWorld.Player;
using OpenWorld.Rules.OnFoot;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>The player's own clothes obey his keys and hinder his legs. Stands beside his <see cref="Mundu"/>; what they do is a rule
    /// (<see cref="Wearing"/>).</summary>
    [RequireComponent(typeof(Mundu))]
    public sealed class HisClothes : MonoBehaviour, IWearer
    {
        [SerializeField]
        PlayerWalker _walker;

        PlayerBody _body;

        DressKeys IWearer.Keys
        {
            get
            {
                GameControls controls = GameControls.Instance;
                return new DressKeys(
                    controls.Mundu.WasPressedThisFrame(),
                    controls.Shirt.WasPressedThisFrame(),
                    controls.MunduOff.WasPressedThisFrame()
                );
            }
        }

        OnFootNow IWearer.Now
        {
            get
            {
                bool onHisFeet = _walker.Now is Doing.Walking or Doing.Landing or Doing.Pushing;
                bool handsAndFeet = !onHisFeet && _walker.Now is not (Doing.Jumping or Doing.Falling);
                return new OnFootNow(onHisFeet, handsAndFeet, _walker.Steered, _walker.Running);
            }
        }

        bool IWearer.Running => _walker.Running;
        bool IWearer.Sits => _body && _body.SeatedAtTheWheel;
        bool IWearer.Astride => _body && _body.SeatedAstride;

        void IWearer.Runs(float freely) => _walker.Freely = freely;

        public void BelongTo(PlayerWalker walker) => _walker = walker;

        void Awake() => _body = GetComponent<PlayerBody>();
    }
}
