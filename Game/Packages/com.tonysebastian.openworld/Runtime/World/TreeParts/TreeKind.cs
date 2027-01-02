using System;
using System.Collections.Generic;
using OpenWorld.Rules.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace OpenWorld.World
{
    /// <summary>One kind of tree: its shapes, and for the picture that is being drawn the trees that stand in each of them.</summary>
    sealed class TreeKind
    {
        const int AtOnce = 500;
        const string Crossing = "LOD_FADE_CROSSFADE";

        static readonly int SeenId = Shader.PropertyToID("_ShapeSeen");
        static readonly int StepsId = Shader.PropertyToID("_ShapeSteps");
        static readonly int EyeId = Shader.PropertyToID("_ShapeEye");

        readonly ShapeSteps _steps;
        readonly Shape[] _shapes;
        readonly float _size;
        readonly Vector3 _middle;

        public TreeKind(GameObject prefab)
        {
            var group = prefab.GetComponent<LODGroup>();
            LOD[] lods = group.GetLODs();
            _steps = new ShapeSteps(Array.ConvertAll(lods, lod => lod.screenRelativeTransitionHeight));
            _shapes = new Shape[lods.Length];
            for (int i = 0; i < lods.Length; i++)
            {
                _shapes[i] = new Shape(lods[i].renderers[0], StepsOf(i));
            }

            _size = group.size;
            _middle = group.localReferencePoint;
        }

        // From where to where the shape goes, and from where to where it came.
        Vector4 StepsOf(int shape) =>
            shape == 0
                ? new Vector4(_steps.Ends(0), _steps.Begins(0), 1e6f, 2e6f)
                : new Vector4(_steps.Ends(shape), _steps.Begins(shape), _steps.Ends(shape - 1), _steps.Begins(shape - 1));

        /// <summary>The middle of a tree that stands there, and how far its leaves reach from it at most.</summary>
        public Vector3 Middle(Vector3 foot, float scale, out float reach)
        {
            reach = _size * scale * 0.75f;
            return foot + _middle * scale;
        }

        /// <summary>Puts a tree into the picture, and its shadow.</summary>
        public void Take(in Matrix4x4 at, float scale, float away, in TreeLook look, bool seen, bool shadow)
        {
            int shape = _steps.Of(_size * scale * look.High / Mathf.Max(away, 0.01f), out bool goesOver);
            if (shape == SeenShape.None)
            {
                return;
            }

            if (shadow && _shapes[shape].Casts)
            {
                _shapes[shape].Shadows.Add(at);
            }

            if (!seen)
            {
                return;
            }

            goesOver &= !look.Map; // a map has no softness, the shader reckons with distances
            (goesOver ? _shapes[shape].Going : _shapes[shape].Whole).Add(at);
            if (goesOver && shape + 1 < _shapes.Length)
            {
                _shapes[shape + 1].Going.Add(at);
            }
        }

        /// <summary>Draws all that were taken, and forgets them.</summary>
        public void Draw(in TreeLook look, RenderParams how)
        {
            foreach (Shape shape in _shapes)
            {
                shape.Draw(look, how, new Vector4(_size * look.High, _middle.y, 0f, 1f));
            }
        }

        public void Destroy()
        {
            foreach (Shape shape in _shapes)
            {
                shape.Destroy();
            }
        }

        sealed class Shape
        {
            readonly Mesh _mesh;
            readonly Material[] _whole;
            readonly Material[] _going; // the same, in which each point asks whether it is still or already there
            readonly Vector4 _steps;
            readonly MaterialPropertyBlock _tells = new MaterialPropertyBlock();

            public Shape(Renderer of, Vector4 steps)
            {
                _mesh = of.GetComponent<MeshFilter>().sharedMesh;
                _whole = of.sharedMaterials;
                _going = Array.ConvertAll(_whole, m => new Material(m) { hideFlags = HideFlags.DontSave });
                foreach (Material material in _going)
                {
                    material.EnableKeyword(Crossing);
                }

                _steps = steps;
                Casts = of.shadowCastingMode != ShadowCastingMode.Off;
            }

            public bool Casts { get; }

            public List<Matrix4x4> Whole { get; } = new List<Matrix4x4>();

            public List<Matrix4x4> Going { get; } = new List<Matrix4x4>();

            public List<Matrix4x4> Shadows { get; } = new List<Matrix4x4>();

            public void Draw(in TreeLook look, RenderParams how, Vector4 seen)
            {
                how.shadowCastingMode = ShadowCastingMode.Off;
                how.receiveShadows = true;
                Draw(Whole, _whole, how);
                _tells.SetVector(SeenId, seen);
                _tells.SetVector(StepsId, _steps);
                _tells.SetVector(EyeId, look.Eye);
                how.matProps = _tells;
                Draw(Going, _going, how);
                how.matProps = null;
                how.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                Draw(Shadows, _whole, how);
            }

            public void Destroy()
            {
                foreach (Material material in _going)
                {
                    UnityEngine.Object.Destroy(material);
                }
            }

            void Draw(List<Matrix4x4> trees, Material[] materials, RenderParams how)
            {
                for (int part = 0; part < materials.Length && trees.Count > 0; part++)
                {
                    how.material = materials[part];
                    for (int first = 0; first < trees.Count; first += AtOnce)
                    {
                        Graphics.RenderMeshInstanced(how, _mesh, part, trees, Mathf.Min(AtOnce, trees.Count - first), first);
                    }
                }

                trees.Clear();
            }
        }
    }
}
