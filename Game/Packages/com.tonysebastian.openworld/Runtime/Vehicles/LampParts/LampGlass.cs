using System;
using UnityEngine;

namespace OpenWorld.Vehicles
{
    /// <summary>The glass of a vehicle's lamps: it glows, the tail lamps brighter on the brake. Changed only when something is switched.</summary>
    sealed class LampGlass
    {
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        static readonly Color Lit = new Color(7f, 6.4f, 5.0f);
        static readonly Color Unlit = new Color(0.25f, 0.24f, 0.20f);
        static readonly Color Red = new Color(3.2f, 0.10f, 0.05f);

        readonly Headlamps.Glass[] _glass;
        readonly MaterialPropertyBlock _look = new MaterialPropertyBlock();
        bool _on;
        bool _back;
        float _tail = -1f;

        public LampGlass(Headlamps.Glass[] glass) => _glass = Array.FindAll(glass, g => g.Of);

        /// <param name="tail">0 to 1.</param>
        /// <param name="back">Driven backwards: the white lamps behind are lit.</param>
        public void Glow(bool on, float tail, bool back)
        {
            if (on == _on && tail == _tail && back == _back)
            {
                return;
            }

            _on = on;
            _tail = tail;
            _back = back;
            Color head = on ? Lit : Unlit;
            foreach (Headlamps.Glass g in _glass)
            {
                g.Of.GetPropertyBlock(_look, g.Part);
                _look.SetColor(
                    Emission,
                    g.Tail ? Red * tail
                        : g.Reverse ? (back ? Lit : Color.black)
                        : head
                );
                g.Of.SetPropertyBlock(_look, g.Part);
            }
        }
    }
}
