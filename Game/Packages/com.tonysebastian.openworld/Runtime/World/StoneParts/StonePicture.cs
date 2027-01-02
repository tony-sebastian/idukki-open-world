using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OpenWorld.World
{
    /// <summary>The boulders as they are drawn: each shape once near and once far, many times over in one go.</summary>
    sealed class StonePicture
    {
        const float NearTo = 75f;
        const float FarTo = 420f;
        const float LittleTo = 110f; // what is too small to touch is not seen further off
        const float Shadows = 40f;
        const int AtOnce = 500;

        readonly StoneField.Stone[] _stones;
        readonly StoneField.Shape[] _shapes;
        readonly StoneGroups _groups;
        readonly List<Matrix4x4>[] _draw; // two for each shape: near, far
        readonly Plane[] _sides = new Plane[6];

        public StonePicture(StoneField.Stone[] stones, StoneField.Shape[] shapes, StoneGroups groups)
        {
            _stones = stones;
            _shapes = shapes;
            _groups = groups;
            _draw = new List<Matrix4x4>[shapes.Length * 2];
            for (int i = 0; i < _draw.Length; i++)
            {
                _draw[i] = new List<Matrix4x4>();
            }
        }

        public void Draw(Camera eye, Material rock, int layer)
        {
            Vector3 from = eye.transform.position;
            GeometryUtility.CalculateFrustumPlanes(eye.cullingMatrix, _sides);
            foreach (List<Matrix4x4> l in _draw)
            {
                l.Clear();
            }

            foreach (StoneGroups.Group g in _groups.All)
            {
                if (IsSeen(g.Box, from))
                {
                    Take(g, from);
                }
            }

            for (int k = 0; k < _draw.Length; k++)
            {
                bool near = k % 2 == 0;
                StoneField.Shape shape = _shapes[k / 2];
                Draw(
                    near ? shape.Near : shape.Far,
                    _draw[k],
                    new RenderParams(rock)
                    {
                        camera = eye,
                        layer = layer,
                        receiveShadows = true,
                        shadowCastingMode = near ? ShadowCastingMode.On : ShadowCastingMode.Off,
                        worldBounds = new Bounds(from, Vector3.one * (FarTo * 2.2f)),
                    }
                );
            }
        }

        static void Draw(Mesh mesh, List<Matrix4x4> at, RenderParams how)
        {
            for (int first = 0; first < at.Count; first += AtOnce)
            {
                Graphics.RenderMeshInstanced(how, mesh, 0, at, Mathf.Min(AtOnce, at.Count - first), first);
            }
        }

        // Near ones also behind him: their shadows may fall into the picture.
        bool IsSeen(Bounds box, Vector3 from)
        {
            float away = Mathf.Sqrt(box.SqrDistance(from));
            return away <= Shadows || (away <= FarTo && GeometryUtility.TestPlanesAABB(_sides, box));
        }

        void Take(StoneGroups.Group group, Vector3 from)
        {
            foreach (int i in group.Stones)
            {
                float away = (_groups.Middle(i) - from).magnitude;
                if (away > (_stones[i].Solid ? FarTo : LittleTo))
                {
                    continue;
                }

                _draw[_stones[i].Shape * 2 + (away > NearTo ? 1 : 0)].Add(_groups.At(i));
            }
        }
    }
}
