using System.Collections.Generic;
using OpenWorld.Rules.Vehicles;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using StringComparison = System.StringComparison;

namespace OpenWorld.Vehicles
{
    /// <summary>The metal and the glass of one vehicle: dented, broken, charred, and made as new again. How deep a dent goes is the rules' (Dent).</summary>
    public sealed partial class Bodywork
    {
        const string GlassEnding = "_Glass";
        const string BrokenGlass = "Broken Glass";

        [AutoStaticsCleanup]
        static Material _nothing;

        readonly Component _vehicle;
        readonly MeshFilter _metal;
        readonly Dictionary<Renderer, Material[]> _were = new Dictionary<Renderer, Material[]>();
        Mesh _mine;
        Mesh _original;
        Vector3[] _shape;
        Vector3[] _bent;

        public Bodywork(Component vehicle, MeshFilter metal)
        {
            _vehicle = vehicle;
            _metal = metal;
        }

        public bool GlassGone { get; private set; }

        /// <summary>The deepest dent so far, in metres.</summary>
        public float DeepestSoFar { get; private set; }

        /// <summary>Glass that has fallen out: a see-through material with no colour at all.</summary>
        static Material Nothing
        {
            get
            {
                if (_nothing)
                {
                    return _nothing;
                }

                _nothing = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"))
                {
                    name = BrokenGlass,
                    renderQueue = 3000,
                };
                _nothing.SetFloat("_Surface", 1f);
                _nothing.SetFloat("_SrcBlend", 0f);
                _nothing.SetFloat("_DstBlend", 1f);
                _nothing.SetFloat("_ZWrite", 0f);
                _nothing.SetColor("_BaseColor", Color.clear);
                return _nothing;
            }
        }

        public void Destroy()
        {
            if (_mine)
            {
                Object.Destroy(_mine);
            }
        }

        /// <summary>Pushes the metal in round a place.</summary>
        public void Push(Vector3 at, Vector3 push, float change)
        {
            var dent = new Dent(change);
            if (dent.Depth <= 0f || !Bends())
            {
                return;
            }

            Vector3 centre = _metal.transform.InverseTransformPoint(at);
            Vector3 way = _metal.transform.InverseTransformDirection(push).normalized;
            for (int i = 0; i < _bent.Length; i++)
            {
                float away = (_bent[i] - centre).magnitude;
                if (away >= dent.Reach)
                {
                    continue;
                }

                Vector3 s = _shape[i];
                float goes = dent.At(away, Mathf.PerlinNoise(s.x * 7f + s.y * 5f + 30f, s.z * 7f + 30f));
                Vector3 moved = Vector3.ClampMagnitude(_bent[i] + way * goes - s, Dent.Deepest);
                _bent[i] = s + moved;
                DeepestSoFar = Mathf.Max(DeepestSoFar, moved.magnitude);
            }

            _mine.vertices = _bent;
            _mine.RecalculateNormals();
            _mine.RecalculateBounds();
        }

        public void BreakGlass()
        {
            if (GlassGone)
            {
                return;
            }

            GlassGone = true;
            Change(null, slot => slot && slot.name.EndsWith(GlassEnding, StringComparison.Ordinal), Nothing);
        }

        /// <summary>Burnt all over, but for what is not the vehicle's own (<paramref name="but"/>).</summary>
        public void Char(Material burnt, Transform but) => Change(but, slot => !slot || slot.name != BrokenGlass, burnt);

        public void AsNew()
        {
            GlassGone = false;
            DeepestSoFar = 0f;
            foreach (KeyValuePair<Renderer, Material[]> was in _were)
            {
                if (was.Key)
                {
                    was.Key.sharedMaterials = was.Value;
                }
            }

            if (!_mine)
            {
                return;
            }

            _metal.sharedMesh = _original;
            Object.Destroy(_mine);
            _mine = null;
        }

        // Its own copy of the metal, made at the first dent.
        bool Bends()
        {
            if (_mine)
            {
                return true;
            }

            if (!_metal || !_metal.sharedMesh.isReadable)
            {
                return false;
            }

            _original = _metal.sharedMesh;
            _mine = Object.Instantiate(_original);
            _mine.name = _original.name + " (dented)";
            _mine.MarkDynamic();
            _shape = _original.vertices;
            _bent = _original.vertices;
            _metal.sharedMesh = _mine;
            return true;
        }

        void Change(Transform but, System.Predicate<Material> which, Material into)
        {
            foreach (MeshRenderer r in _vehicle.GetComponentsInChildren<MeshRenderer>())
            {
                if (but && r.transform.IsChildOf(but))
                {
                    continue;
                }

                Material[] slots = r.sharedMaterials;
                if (!System.Array.Exists(slots, which))
                {
                    continue;
                }

                if (!_were.ContainsKey(r))
                {
                    _were[r] = r.sharedMaterials;
                }

                for (int i = 0; i < slots.Length; i++)
                {
                    if (which(slots[i]))
                    {
                        slots[i] = into;
                    }
                }

                r.sharedMaterials = slots;
            }
        }
    }
}
