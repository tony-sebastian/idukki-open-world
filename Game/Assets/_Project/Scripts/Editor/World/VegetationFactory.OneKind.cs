using System.Collections.Generic;
using Idukki.Editor.Art;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    public static partial class VegetationFactory
    {
        sealed class OneKind
        {
            readonly string _gen;
            readonly string _name;
            readonly Material _bark;
            readonly Material _leaves;
            readonly float _lod1At;
            readonly float _billboardAt;
            readonly float _cullAt;
            readonly float _trunkRadius;
            readonly bool _billboard;
            readonly string _model;
            Mesh _m0;
            Mesh _m1;
            Bounds _b;
            Material[] _mats;
            Material _billboardMat;
            Mesh _billboardMesh;

            public OneKind(
                string gen,
                string name,
                Material bark,
                Material leaves,
                float lod1At,
                float billboardAt,
                float cullAt,
                float trunkRadius,
                bool billboard,
                string model
            )
            {
                _gen = gen;
                _name = name;
                _bark = bark;
                _leaves = leaves;
                _lod1At = lod1At;
                _billboardAt = billboardAt;
                _cullAt = cullAt;
                _trunkRadius = trunkRadius;
                _billboard = billboard;
                _model = model;
            }

            public Prototype Run()
            {
                LoadMeshes();
                return Assembled();
            }

            void LoadMeshes()
            {
                _m0 = MaterialLibrary
                    .Load<GameObject>(Models + "SM_" + (_model ?? _name) + "_LOD0.fbx")
                    .GetComponentInChildren<MeshFilter>()
                    .sharedMesh;
                _m1 = MaterialLibrary
                    .Load<GameObject>(Models + "SM_" + (_model ?? _name) + "_Far1.fbx")
                    .GetComponentInChildren<MeshFilter>()
                    .sharedMesh;
                _b = _m0.bounds;
                _mats = _m0.subMeshCount > 1 ? new[] { _bark, _leaves } : new[] { _leaves }; // card-only plants have no bark part
                Debug.Log($"IDUKKI_VEG {_name} bounds centre {_b.center} size {_b.size} submeshes {_m0.subMeshCount}");

                _billboardMat = null;
                _billboardMesh = null;
                if (_billboard)
                {
                    (_billboardMesh, _billboardMat) = FarTreeBaker.Bake(_gen, _name, _m0, _mats, _b);
                }
            }

            Prototype Assembled()
            {
                return new Prototype
                {
                    Name = _name,
                    Prefab = Assemble(false),
                    SolidPrefab = _trunkRadius > 0f ? Assemble(true) : null,
                    Height = _b.size.y,
                };
            }

            GameObject Assemble(bool solid)
            {
                var root = new GameObject("PF_" + _name + (solid ? "_Solid" : ""));
                var lods = new List<LOD>();
                Renderer Child(string n, Mesh mesh, Material[] ms, ShadowCastingMode shadows)
                {
                    var g = new GameObject(n);
                    g.transform.SetParent(root.transform, false);
                    g.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var r = g.AddComponent<MeshRenderer>();
                    r.sharedMaterials = ms;
                    r.shadowCastingMode = shadows;
                    return r;
                }
                lods.Add(new LOD(_lod1At, new[] { Child("LOD0", _m0, _mats, ShadowCastingMode.On) }));
                lods.Add(new LOD(_billboard ? _billboardAt : _cullAt, new[] { Child("LOD1", _m1, _mats, ShadowCastingMode.On) }));
                if (_billboard)
                {
                    lods.Add(new LOD(_cullAt, new[] { Child("LOD2", _billboardMesh, new[] { _billboardMat }, ShadowCastingMode.Off) }));
                }

                var group = root.AddComponent<LODGroup>();
                group.fadeMode = LODFadeMode.CrossFade;
                for (int i = 0; i < lods.Count; i++)
                {
                    LOD l = lods[i];
                    l.fadeTransitionWidth = 0.3f;
                    lods[i] = l;
                }
                group.SetLODs(lods.ToArray());
                group.RecalculateBounds();
                if (solid && _trunkRadius > 0f)
                {
                    var c = root.AddComponent<CapsuleCollider>();
                    c.radius = _trunkRadius;
                    c.height = 5f;
                    c.center = new Vector3(0, 2.2f, 0);
                }
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, _gen + "/Vegetation/" + root.name + ".prefab");
                Object.DestroyImmediate(root);
                return prefab;
            }
        }
    }
}
