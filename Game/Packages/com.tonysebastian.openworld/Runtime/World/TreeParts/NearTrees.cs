using System.Collections.Generic;
using OpenWorld.Core;
using OpenWorld.Rules.World;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace OpenWorld.World
{
    /// <summary>How an eye sees the trees.</summary>
    readonly struct TreeLook
    {
        public TreeLook(Camera eye)
        {
            Eye = eye.transform.position;
            Map = eye.orthographic;
            High = Map
                ? QualitySettings.lodBias / (2f * eye.orthographicSize)
                : SeenShape.Height(1f, 1f, eye.fieldOfView, QualitySettings.lodBias);
            Shadows = ShadowsTo(eye);
            Thrown = new ThrownShadow((RenderSettings.sun ? RenderSettings.sun.transform.forward : Vector3.down).ToRule());
        }

        public Vector3 Eye { get; }

        /// <summary>It looks as a map does: what is far off is as large as what is near.</summary>
        public bool Map { get; }

        /// <summary>The share of the picture that a metre takes a metre away.</summary>
        public float High { get; }

        /// <summary>So far from it there are shadows at the most, in metres; 0 if it sees none.</summary>
        public float Shadows { get; }

        /// <summary>How the shadows fall now.</summary>
        public ThrownShadow Thrown { get; }

        static float ShadowsTo(Camera eye)
        {
            bool casts = eye.TryGetComponent(out UniversalAdditionalCameraData how) && how.renderShadows;
            UniversalRenderPipelineAsset picture = UniversalRenderPipeline.asset;
            return casts && picture ? ThrownShadow.Corner(picture.shadowDistance, eye.fieldOfView, eye.aspect) : 0f;
        }
    }

    /// <summary>
    /// The trees near him, of all squares, each kind and shape drawn in one go. (As trees of small terrains, one for every cell, the engine drew each cell for
    /// itself: of 1,150 draws 530, and a third of the processor's time on the owner's phone.) For every eye it is asked anew which trees it sees.
    /// </summary>
    sealed class NearTrees
    {
        readonly Dictionary<Mesh, TreeKind> _kinds = new Dictionary<Mesh, TreeKind>();
        readonly Dictionary<GameObject, TreeKind> _kindOf = new Dictionary<GameObject, TreeKind>();
        readonly List<TreeCell> _cells = new List<TreeCell>();
        readonly Plane[] _sides = new Plane[6];

        /// <summary>A cell whose trees are drawn from now on.</summary>
        public TreeCell Add(Terrain ground, int from, int to)
        {
            var cell = new TreeCell(ground, from, to, KindOf);
            _cells.Add(cell);
            return cell;
        }

        public void Remove(TreeCell cell) => _cells.Remove(cell);

        public void Draw(Camera eye, int layer)
        {
            var look = new TreeLook(eye);
            GeometryUtility.CalculateFrustumPlanes(eye.cullingMatrix, _sides); // the view from above lends itself his (DevTools/Top)
            foreach (TreeCell cell in _cells)
            {
                Take(cell, look);
            }

            var how = new RenderParams
            {
                camera = eye,
                layer = layer,
                renderingLayerMask = RenderingLayerMask.defaultRenderingLayerMask,
                worldBounds = new Bounds(look.Eye, Vector3.one * (FarForest.TreesTo * 2f + 100f)),
            };
            foreach (TreeKind kind in _kinds.Values)
            {
                kind.Draw(look, how);
            }
        }

        public void Destroy()
        {
            foreach (TreeKind kind in _kinds.Values)
            {
                kind.Destroy();
            }
        }

        void Take(TreeCell cell, in TreeLook look)
        {
            float throwsFrom = look.Shadows > 0f ? look.Shadows + look.Thrown.Length(cell.Box.size.y) : 0f;
            bool mayCast = cell.Box.SqrDistance(look.Eye) < throwsFrom * throwsFrom;
            if (!mayCast && !GeometryUtility.TestPlanesAABB(_sides, cell.Box))
            {
                return;
            }

            float reach = FarForest.TreesTo;
            foreach (ref readonly TreeCell.Tree tree in cell.Trees)
            {
                var flat = new Vector2(tree.Foot.x - look.Eye.x, tree.Foot.z - look.Eye.z);
                if (flat.sqrMagnitude >= reach * reach)
                {
                    continue; // only its card is left
                }

                Vector3 from = tree.Middle - look.Eye;
                bool seen = IsSeen(tree.Middle, tree.Reach);
                bool shadow = mayCast && look.Thrown.FallsWithin(from.ToRule(), tree.Reach * 1.4f, look.Shadows);
                if (seen || shadow)
                {
                    tree.Kind.Take(tree.At, tree.Scale, look.Map ? 1f : from.magnitude, look, seen, shadow);
                }
            }
        }

        bool IsSeen(Vector3 middle, float reach)
        {
            foreach (Plane side in _sides)
            {
                if (side.GetDistanceToPoint(middle) < -reach)
                {
                    return false;
                }
            }

            return true;
        }

        // The same tree with and without a trunk to walk against is one kind here.
        TreeKind KindOf(GameObject prefab)
        {
            if (_kindOf.TryGetValue(prefab, out TreeKind kind))
            {
                return kind;
            }

            Mesh finest = prefab.GetComponent<LODGroup>().GetLODs()[0].renderers[0].GetComponent<MeshFilter>().sharedMesh;
            if (!_kinds.TryGetValue(finest, out kind))
            {
                _kinds[finest] = kind = new TreeKind(prefab);
            }

            return _kindOf[prefab] = kind;
        }
    }
}
