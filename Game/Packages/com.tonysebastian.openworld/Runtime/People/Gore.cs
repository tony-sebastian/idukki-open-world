using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OpenWorld.People
{
    /// <summary>Blood and what a blade takes off. For adults only, as the whole game is; nothing here is ever used on a child (<see
    /// cref="OpenWorld.People.Person.IsChild"/>).</summary>
    public static partial class Gore
    {
        const int MostStains = 40;

        [AutoStaticsCleanup]
        static GameObject _spray;

        [AutoStaticsCleanup]
        static Material _stain;

        [AutoStaticsCleanup]
        static Material _flesh;

        [AutoStaticsCleanup]
        static readonly Queue<GameObject> Stains = new Queue<GameObject>();

        [AutoStaticsCleanup]
        static Mesh _quad;

        public static void Use(GameObject spray, Material stain, Material flesh)
        {
            _spray = spray;
            _stain = stain;
            _flesh = flesh;
            Stains.Clear();
        }

        /// <summary>A burst of blood from a wound, on its way in a direction, and stains where it comes down.</summary>
        public static void Spray(Vector3 at, Vector3 way, float much, Transform from = null)
        {
            if (!_spray)
            {
                return;
            }

            GameObject s = Object.Instantiate(_spray, at, Quaternion.LookRotation((way + Vector3.up * 0.55f).normalized), from);
            foreach (ParticleSystem p in s.GetComponentsInChildren<ParticleSystem>())
            {
                ParticleSystem.MainModule m = p.main;
                m.startSpeedMultiplier *= Mathf.Lerp(0.7f, 1.4f, much);
                p.Emit(Mathf.RoundToInt(p.main.maxParticles * much));
                if (from)
                {
                    p.Play();
                }
            }
            Object.Destroy(s, from ? 7f : 3f);
            for (int i = 0; i < Mathf.CeilToInt(5 * much); i++)
            {
                Stain(
                    at + way.normalized * Random.Range(0.1f, 1.6f) + Random.insideUnitSphere * 0.4f,
                    Random.Range(0.15f, 0.5f) * Mathf.Lerp(0.8f, 1.6f, much)
                );
            }
        }

        public static void Stain(Vector3 over, float size)
        {
            if (
                !_stain
                || !Physics.Raycast(over + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 4f, ~0, QueryTriggerInteraction.Ignore)
                || hit.rigidbody
            )
            {
                return;
            }

            if (!_quad)
            {
                _quad = new Mesh
                {
                    name = "Stain",
                    vertices = new[]
                    {
                        new Vector3(-0.5f, 0f, -0.5f),
                        new Vector3(-0.5f, 0f, 0.5f),
                        new Vector3(0.5f, 0f, 0.5f),
                        new Vector3(0.5f, 0f, -0.5f),
                    },
                    uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right },
                    triangles = new[] { 0, 1, 2, 0, 2, 3 },
                    normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up },
                };
                _quad.RecalculateBounds();
            }
            GameObject g;
            if (Stains.Count >= MostStains && Stains.Dequeue() is var old && old)
            {
                g = old;
            }
            else
            {
                g = new GameObject("Blood Stain");
                g.AddComponent<MeshFilter>().sharedMesh = _quad;
                MeshRenderer r = g.AddComponent<MeshRenderer>();
                r.sharedMaterial = _stain;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            g.transform.SetPositionAndRotation(
                hit.point + hit.normal * 0.012f,
                Quaternion.FromToRotation(Vector3.up, hit.normal) * Quaternion.Euler(0f, Random.value * 360f, 0f)
            );
            g.transform.localScale = Vector3.one * size;
            Stains.Enqueue(g);
        }

        /// <summary>
        /// Takes the head off: the triangles that follow the head bone are copied, as they are at this moment, into a thing of its own that falls and rolls; on
        /// the body the head is shrunk to nothing. Both cuts are closed with flesh.
        /// </summary>
        /// <summary>The triangles that hang on the bones of the head, or nothing.</summary>
        static Mesh PartOf(int[] t, BoneWeight[] weights, bool[] ofHead, Vector3[] v, Vector3[] n, Vector2[] uv, Matrix4x4 to)
        {
            var map = new Dictionary<int, int>();
            var V = new List<Vector3>();
            var N = new List<Vector3>();
            var U = new List<Vector2>();
            var T = new List<int>();
            bool On(int i)
            {
                BoneWeight w = weights[i];
                return (ofHead[w.boneIndex0] ? w.weight0 : 0f)
                        + (ofHead[w.boneIndex1] ? w.weight1 : 0f)
                        + (ofHead[w.boneIndex2] ? w.weight2 : 0f)
                    > 0.5f;
            }
            for (int i = 0; i < t.Length; i += 3)
            {
                if (!On(t[i]) || !On(t[i + 1]) || !On(t[i + 2]))
                {
                    continue;
                }

                for (int k = 0; k < 3; k++)
                {
                    int o = t[i + k];
                    if (!map.TryGetValue(o, out int m))
                    {
                        map[o] = m = V.Count;
                        V.Add(to.MultiplyPoint3x4(v[o]));
                        N.Add(to.MultiplyVector(n[o]).normalized);
                        U.Add(uv[o]);
                    }
                    T.Add(m);
                }
            }
            if (T.Count == 0)
            {
                return null;
            }

            var mesh = new Mesh { name = "Head part" };
            mesh.SetVertices(V);
            mesh.SetNormals(N);
            mesh.SetUVs(0, U);
            mesh.SetTriangles(T, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        /// <summary>The part of one skin that belongs to the head, as things of their own under the root.</summary>
        static void TakeHeadOf(SkinnedMeshRenderer skin, Transform head, Transform root)
        {
            Mesh source = skin.sharedMesh;
            if (!source.isReadable)
            {
                return;
            }

            Transform[] bones = skin.bones;
            var ofHead = new bool[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                ofHead[i] = bones[i] && (bones[i] == head || bones[i].IsChildOf(head));
            }

            BoneWeight[] weights = source.boneWeights;
            var now = new Mesh();
            skin.BakeMesh(now, true);
            Vector3[] v = now.vertices;
            Vector3[] n = now.normals;
            Vector2[] uv = source.uv;
            Matrix4x4 to = root.worldToLocalMatrix * skin.transform.localToWorldMatrix;
            for (int part = 0; part < source.subMeshCount; part++)
            {
                Mesh mesh = PartOf(source.GetTriangles(part), weights, ofHead, v, n, uv, to);
                if (!mesh)
                {
                    continue;
                }

                var go = new GameObject(skin.name);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = skin.sharedMaterials[part];
            }
            Object.Destroy(now);
        }

        static void Throw(GameObject root, Vector3 way)
        {
            var ball = root.AddComponent<SphereCollider>();
            ball.radius = 0.105f;
            ball.center = Vector3.zero;
            var body = root.AddComponent<Rigidbody>();
            body.mass = 4.5f;
            body.angularDamping = 1.2f;
            body.linearDamping = 0.1f;
            body.linearVelocity = way.normalized * 2.1f + Vector3.up * 2.6f;
            body.angularVelocity = Vector3.Cross(Vector3.up, way.normalized) * 7f;
        }

        public static GameObject Behead(Animator person, Vector3 way)
        {
            Transform head = person.GetBoneTransform(HumanBodyBones.Head);
            Transform neck = person.GetBoneTransform(HumanBodyBones.Neck);
            if (!head)
            {
                return null;
            }

            Vector3 cut = Vector3.Lerp(head.position, (neck ? neck : head).position, 0.25f);
            var root = new GameObject("Severed Head");
            root.transform.SetPositionAndRotation(head.position + Vector3.up * 0.09f, person.transform.rotation);
            foreach (SkinnedMeshRenderer skin in person.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                TakeHeadOf(skin, head, root.transform);
            }
            Stump(root.transform, cut, Vector3.one * 0.105f);
            Stump(neck ? neck : head.parent, cut, Vector3.one * 0.115f);
            head.localScale = Vector3.one * 0.0001f;
            Throw(root, way);
            Object.Destroy(root, 90f);
            return root;
        }

        static void Stump(Transform on, Vector3 at, Vector3 size)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            g.name = "Cut";
            Object.Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(on, true);
            g.transform.position = at;
            Vector3 s = on.lossyScale;
            g.transform.localScale = new Vector3(size.x / s.x, size.y * 0.45f / s.y, size.z / s.z);
            g.GetComponent<MeshRenderer>().sharedMaterial = _flesh;
        }
    }
}
