using Idukki.Rules.World;
using UnityEngine;

namespace Idukki.World
{
    /// <summary>Roads in the wet: darker and smoother. Their materials are assets shared by every square, so they are given back dry.</summary>
    sealed class WetRoads
    {
        static readonly int Smooth = Shader.PropertyToID("_Smoothness");
        static readonly int Base = Shader.PropertyToID("_BaseColor");

        readonly Material[] _roads;
        readonly float[] _smooth;
        readonly Color[] _colour;

        public WetRoads(Material[] roads)
        {
            _roads = roads;
            _smooth = System.Array.ConvertAll(roads, m => m.GetFloat(Smooth));
            _colour = System.Array.ConvertAll(roads, m => m.GetColor(Base));
        }

        public void Show(float wet)
        {
            float darker = Overcast.WetDarker(wet);
            var tint = new Color(darker, darker, darker + 0.02f * wet, 1f);
            for (int i = 0; i < _roads.Length; i++)
            {
                _roads[i].SetFloat(Smooth, _smooth[i] * Overcast.WetSmoother(wet));
                _roads[i].SetColor(Base, _colour[i] * tint);
            }
        }
    }
}
