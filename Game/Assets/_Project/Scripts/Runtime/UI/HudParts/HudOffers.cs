using System.Linq;
using Idukki.Controls;
using Idukki.People;
using Idukki.Player;
using Idukki.Rules.Display;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>What he can do here and with which key, what came of it, and the dark while he sleeps.</summary>
    sealed class HudOffers
    {
        readonly Label _prompt;
        readonly Label _notice;
        readonly VisualElement _sleep;
        readonly PlayerSession _player;
        readonly Talk _talk;
        readonly HomeLife _home;
        readonly FareWork _work;
        readonly bool _touch;
        Offer _offer;
        string _offered = "";
        string _words = "";

        public HudOffers(VisualElement root, PlayerSession player, bool touch)
        {
            _prompt = root.Q<Label>("prompt");
            _notice = root.Q<Label>("notice");
            _sleep = root.Q("sleep");
            _player = player;
            _touch = touch;
            _talk = player.GetComponent<Talk>();
            _home = player.GetComponent<HomeLife>();
            _work = player.GetComponent<FareWork>();
        }

        public void Step()
        {
            bool forWork = _work.Offer.Length > 0;
            string offered = forWork ? _work.Offer : _home.Offer;
            Offer offer = Prompts.What(_player.CanGetIn, _player.CanRight, _talk.Near && !_talk.Speaking && !_talk.AtCounter);
            if (offer != _offer || offered != _offered)
            {
                _offer = offer;
                _offered = offered;
                _words = Words(forWork);
            }

            _prompt.Tell(_words);
            _notice.Tell(_home.Notice.Length > 0 ? _home.Notice : _work.Notice);
            _sleep.style.opacity = _home.Dark;
            _sleep.There(_home.Dark > 0f);
        }

        string Words(bool forWork)
        {
            GameControls controls = GameControls.Instance;
            if (_offer != Offer.Nothing)
            {
                return Prompts.Words(_offer, Key(controls.EnterExit), Key(controls.Talk), _touch);
            }

            return Prompts.Words(_offered, Key(forWork ? controls.Work : controls.Talk), _touch);
        }

        static string Key(InputAction action)
        {
            return GameControls.KeyName(GameControls.Instance.Rebindable.First(e => e.Action == action), false);
        }
    }
}
