using OpenWorld.Player;
using OpenWorld.Rules.Display;
using UnityEngine;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>How he is: his health, his breath under water, the red edge when he is hurt, and the words when he is knocked out.</summary>
    sealed class HudBody
    {
        const int EdgeSize = 96;

        readonly VisualElement _healthFill;
        readonly VisualElement _healthBar;
        readonly VisualElement _breath;
        readonly VisualElement _breathFill;
        readonly VisualElement _edge;
        readonly VisualElement _down;
        readonly PlayerHealth _health;
        readonly PlayerWalker _walker;
        readonly HurtEdge _hurt = new HurtEdge();
        readonly Texture2D _frame = Frame();

        public HudBody(VisualElement root, PlayerHealth health, PlayerWalker walker)
        {
            _healthFill = root.Q("health-fill");
            _healthBar = _healthFill.parent;
            _breath = root.Q("breath");
            _breathFill = root.Q("breath-fill");
            _edge = root.Q("hurt");
            _down = root.Q("down");
            _edge.style.backgroundImage = new StyleBackground(_frame);
            _health = health;
            _walker = walker;
            _health.Damaged += _hurt.Hit;
        }

        public void Forget()
        {
            _health.Damaged -= _hurt.Hit;
            Object.Destroy(_frame);
        }

        public void Step(float dt)
        {
            float health = _health.Fraction;
            _healthFill.Fill(health);
            _healthBar.EnableInClassList("health--low", health < HurtEdge.Low);
            _healthBar.EnableInClassList("health--hurt", health >= HurtEdge.Low && health < HurtEdge.Hurt);
            _edge.style.opacity = _hurt.Step(dt, health);
            _down.There(_health.IsDown);
            _breath.There(_walker.Breath < 0.995f);
            _breathFill.Fill(_walker.Breath);
        }

        // A soft dark-edged frame: clear in the middle, opaque at the corners. Tinted red by the stylesheet.
        static Texture2D Frame()
        {
            var frame = new Texture2D(EdgeSize, EdgeSize, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pixels = new Color32[EdgeSize * EdgeSize];
            for (int i = 0; i < pixels.Length; i++)
            {
                var from = new Vector2((i % EdgeSize + 0.5f) / EdgeSize * 2f - 1f, (i / EdgeSize + 0.5f) / EdgeSize * 2f - 1f);
                float solid = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, from.magnitude / 1.25f));
                pixels[i] = new Color32(255, 255, 255, (byte)(solid * 255f));
            }

            frame.SetPixels32(pixels);
            frame.Apply();
            return frame;
        }
    }
}
