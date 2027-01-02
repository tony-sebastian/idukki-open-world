using OpenWorld.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>The nearest place, the height above the sea and the hour, looked up twice a second.</summary>
    sealed class HudPlace
    {
        const float Every = 0.5f;
        const string Dot = "  \u00b7  ";

        readonly Label _line;
        readonly WorldPlace[] _places;
        readonly float _seaLevel;
        float _next;

        public HudPlace(VisualElement root, WorldPlace[] places, float seaLevel)
        {
            _line = root.Q<Label>("place");
            _places = places;
            _seaLevel = seaLevel;
        }

        public void Step(Vector3 at)
        {
            if (Time.unscaledTime < _next)
            {
                return;
            }

            _next = Time.unscaledTime + Every;
            string line = Mathf.RoundToInt(at.y + _seaLevel) + " m";
            WorldPlace nearest = Nearest(at);
            if (nearest)
            {
                line = nearest.DisplayName + Dot + line;
            }

            if (Daylight.Instance)
            {
                line += Dot + Daylight.Instance.Clock;
            }

            _line.Write(line);
        }

        WorldPlace Nearest(Vector3 at)
        {
            WorldPlace nearest = null;
            float least = float.MaxValue;
            foreach (WorldPlace place in _places)
            {
                float far = (place.transform.position - at).sqrMagnitude;
                if (far >= least)
                {
                    continue;
                }

                least = far;
                nearest = place;
            }

            return nearest;
        }
    }
}
