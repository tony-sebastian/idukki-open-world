using System.Collections.Generic;
using Idukki.Rules.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.World
{
    /// <summary>
    /// The cards of the far forest, of all squares. What lies outside his view or behind a hill is left out, cell by cell of 128 metres (in the view from above
    /// half a kilometre of forest lay red beside it). Whether a hill hides a cell is asked for some with every picture, in turn.
    /// </summary>
    sealed class FarTrees
    {
        /// <summary>An answer about a hill holds until he has gone so many metres.</summary>
        public const float StaysTrue = 30f;

        const int AskedAtOnce = 96; // cells: once round all in about half a second

        readonly List<FarStretch> _stretches = new List<FarStretch>();
        readonly BehindLand _land = new BehindLand();
        readonly Plane[] _sides = new Plane[6];
        readonly List<int> _parts = new List<int>();
        int _next;

        public void Add(LowestLand land, IEnumerable<FarStretch> stretches)
        {
            _land.Add(land);
            _stretches.AddRange(stretches);
        }

        public void Remove(LowestLand land, HashSet<FarStretch> stretches)
        {
            _land.Remove(land);
            _stretches.RemoveAll(stretches.Contains);
        }

        /// <summary>Goes on asking what the land hides from him.</summary>
        public void Ask(Vector3 he)
        {
            const int cells = ForestRuns.Across * ForestRuns.Across;
            for (int i = 0; i < AskedAtOnce && _stretches.Count > 0; i++)
            {
                _next = (_next + 1) % (_stretches.Count * cells);
                _stretches[_next / cells].Ask(_next % cells, he, _land);
            }
        }

        public void Draw(Camera eye, Material look, Vector3 he, float reach, int layer)
        {
            GeometryUtility.CalculateFrustumPlanes(eye.cullingMatrix, _sides);
            bool all = eye.orthographic && eye.cullingMatrix == eye.projectionMatrix * eye.worldToCameraMatrix; // a map of all there is
            var how = new RenderParams(look)
            {
                camera = eye,
                layer = layer,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = true,
                lightProbeUsage = LightProbeUsage.Off,
            };
            foreach (FarStretch stretch in _stretches)
            {
                stretch.Draw(_sides, he, reach, all, _parts, how);
            }
        }
    }
}
