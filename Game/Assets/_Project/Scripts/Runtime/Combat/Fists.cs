using Idukki.Controls;
using Idukki.People;
using Idukki.Player;
using UnityEngine;

namespace Idukki.Combat
{
    /// <summary>The strike button with the urumi put away: a jab, a jab, a straight. Whoever stands before him within an arm's length is hit; a child never is.</summary>
    public sealed class Fists : MonoBehaviour
    {
        const float Arm = 1.05f, Round = 0.5f, Chains = 0.35f;

        public static Fists Instance { get; private set; }
        /// <summary>The clip the body should play now, or null.</summary>
        public string Clip { get; private set; }
        public bool Aiming => Clip != null;
        /// <summary>Somebody was hit, and whether it knocked him down.</summary>
        public static event System.Action<Person, bool> Hit;

        PlayerSession _player; PlayerWalker _walker; GameControls _controls; float _time, _hitAt, _since; int _next; bool _again, _struck; static readonly Collider[] Near = new Collider[24];

        void Awake() { Instance = this; _player = GetComponent<PlayerSession>(); _walker = GetComponent<PlayerWalker>(); _controls = GameControls.Instance; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            bool free = _player.Current == PlayerSession.Mode.OnFoot && !Core.GameState.MenuOpen && _walker.enabled && Time.timeScale > 0f && _walker.Now == Doing.Walking && !(Urumi.Instance && Urumi.Instance.Drawn);
            if (!free) { Clip = null; return; } bool asked = _controls.Strike.WasPressedThisFrame(); _since += Time.deltaTime; if (Clip == null) { if (_since > Chains) _next = 0; if (asked) Begin(); return; }
            _time += Time.deltaTime; if (asked && _time > 0.15f) _again = true; if (!_struck && _time >= _hitAt) { _struck = true; Land(); } if (_time < (Clip == "Punch" ? 0.62f : 0.48f)) return; Clip = null; _since = 0f; if (_again) Begin();
        }

        void Begin() { Clip = _next % 3 == 2 ? "Punch" : "Jab"; _next++; _time = 0f; _hitAt = Clip == "Punch" ? 0.30f : 0.21f; _again = _struck = false; }

        void Land()
        {
            Vector3 way = Camera.main ? Camera.main.transform.forward : transform.forward; way.y = 0f; way.Normalize(); Vector3 chest = transform.position + Vector3.up * 1.25f; int n = Physics.OverlapSphereNonAlloc(chest + way * (Arm * 0.7f), Round, Near, ~0, QueryTriggerInteraction.Ignore); Person met = null; float least = float.MaxValue;
            for (int i = 0; i < n; i++) { var p = Near[i].GetComponentInParent<Person>(); if (!p || p.Dead || p.Down || p.IsChild) continue; float d = (p.transform.position - transform.position).sqrMagnitude; if (d < least) { least = d; met = p; } }
            if (!met) { Audio.EffectSounds.Play("Whoosh", chest + way * 0.5f, 0.45f, 2f, 0.15f); return; } bool fell = met.Beaten(transform.position, Clip == "Punch" ? 42f : 24f); Audio.EffectSounds.Play("Knock", chest + way * 0.8f, 1f, 3f, 0.12f); Hit?.Invoke(met, fell);
        }
    }
}
