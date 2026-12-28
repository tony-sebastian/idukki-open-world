using System;
using System.Collections.Generic;
using Idukki.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.World
{
    /// <summary>
    /// All boulders of a square of the world. A boulder is only a place, a size and a turn; the shapes are a few dozen meshes that the whole world shares and the graphics card
    /// draws many times over. (Each used to be stored as triangles of its own: a hundred thousand of them were most of the size of the game.) Only those near the player can be
    /// touched: a small set of colliders is carried along with him.
    /// </summary>
    [ExecuteAlways, DefaultExecutionOrder(-150)]
    public sealed class StoneField : MonoBehaviour
    {
        [Serializable] public struct Stone { public Vector3 At, Size; public Quaternion Turn; public byte Shape; public bool Solid; }
        /// <summary>One shape: near, far, and the plain body that wheels and feet meet.</summary>
        [Serializable] public struct Shape { public Mesh Near, Far, Body; }

        const float Patch = 64f, NearTo = 75f, FarTo = 420f, LittleTo = 110f, Shadows = 40f, Touch = 20f, Moved = 1.5f; const int Bodies = 72, AtOnce = 500;

        [SerializeField] Stone[] _stones = new Stone[0]; [SerializeField] Shape[] _shapes = new Shape[0]; [SerializeField] Material _rock;

        sealed class Group { public Bounds Box; public readonly List<int> Stones = new List<int>(); }
        readonly List<Group> _groups = new List<Group>(); Matrix4x4[] _at; readonly Plane[] _sides = new Plane[6]; List<Matrix4x4>[] _draw; readonly List<MeshCollider> _bodies = new List<MeshCollider>(); readonly List<(float d, int stone)> _close = new List<(float, int)>(); Vector3 _asked = Vector3.one * 1e9f;

        public int Count => _stones.Length;
        public void Configure(Stone[] stones, Shape[] shapes, Material rock) { _stones = stones; _shapes = shapes; _rock = rock; }

        void OnEnable() { RenderPipelineManager.beginCameraRendering += Draw; _at = null; }
        void OnDisable() { RenderPipelineManager.beginCameraRendering -= Draw; foreach (MeshCollider c in _bodies) if (c) { if (Application.isPlaying) Destroy(c.gameObject); else DestroyImmediate(c.gameObject); } _bodies.Clear(); _asked = Vector3.one * 1e9f; }

        void Prepare()
        {
            _at = new Matrix4x4[_stones.Length]; _groups.Clear(); _draw = new List<Matrix4x4>[_shapes.Length * 2]; for (int i = 0; i < _draw.Length; i++) _draw[i] = new List<Matrix4x4>(); Matrix4x4 square = transform.localToWorldMatrix; var by = new Dictionary<(int, int), Group>();
            for (int i = 0; i < _stones.Length; i++)
            {
                Stone s = _stones[i]; _at[i] = square * Matrix4x4.TRS(s.At, s.Turn, s.Size); var box = new Bounds(_at[i].GetColumn(3), Vector3.one * (Mathf.Max(s.Size.x, s.Size.y, s.Size.z) * 1.4f)); var key = (Mathf.FloorToInt(box.center.x / Patch), Mathf.FloorToInt(box.center.z / Patch)); if (!by.TryGetValue(key, out Group g)) { by[key] = g = new Group { Box = box }; _groups.Add(g); }
                g.Box.Encapsulate(box); g.Stones.Add(i);
            }
        }

        void Draw(ScriptableRenderContext context, Camera eye)
        {
            if (!_rock || _stones.Length == 0 || (eye.cullingMask & (1 << gameObject.layer)) == 0 || eye.cameraType == CameraType.Preview) return; if (_at == null || _at.Length != _stones.Length) Prepare();
            Vector3 from = eye.transform.position; GeometryUtility.CalculateFrustumPlanes(eye, _sides); foreach (List<Matrix4x4> l in _draw) l.Clear(); bool any = false;
            foreach (Group g in _groups)
            {
                float far = Mathf.Sqrt(g.Box.SqrDistance(from)); if (far > FarTo || far > Shadows && !GeometryUtility.TestPlanesAABB(_sides, g.Box)) continue; any = true;
                foreach (int i in g.Stones) { float d = ((Vector3)_at[i].GetColumn(3) - from).magnitude; if (d > FarTo || d > LittleTo && !_stones[i].Solid) continue; _draw[_stones[i].Shape * 2 + (d > NearTo ? 1 : 0)].Add(_at[i]); }
            }
            if (!any) return; for (int k = 0; k < _draw.Length; k++)
            {
                List<Matrix4x4> l = _draw[k]; if (l.Count == 0) continue; bool near = k % 2 == 0; var how = new RenderParams(_rock) { camera = eye, layer = gameObject.layer, receiveShadows = true, shadowCastingMode = near ? ShadowCastingMode.On : ShadowCastingMode.Off, worldBounds = new Bounds(from, Vector3.one * (FarTo * 2.2f)) };
                Mesh mesh = near ? _shapes[k / 2].Near : _shapes[k / 2].Far; for (int first = 0; first < l.Count; first += AtOnce) Graphics.RenderMeshInstanced(how, mesh, 0, l, Mathf.Min(AtOnce, l.Count - first), first);
            }
        }

        void FixedUpdate()
        {
            if (!Application.isPlaying || _stones.Length == 0 || !PlayerSession.Instance) return; Vector3 him = PlayerSession.Instance.transform.position; if ((him - _asked).sqrMagnitude < Moved * Moved) return; _asked = him; if (_at == null) Prepare(); _close.Clear();
            foreach (Group g in _groups) { if (g.Box.SqrDistance(him) > Touch * Touch) continue; foreach (int i in g.Stones) if (_stones[i].Solid) { float d = ((Vector3)_at[i].GetColumn(3) - him).sqrMagnitude; if (d < Touch * Touch) _close.Add((d, i)); } }
            _close.Sort((a, b) => a.d.CompareTo(b.d)); int n = Mathf.Min(Bodies, _close.Count); while (_bodies.Count < n) { var go = new GameObject("Boulder"); go.transform.SetParent(transform, false); _bodies.Add(go.AddComponent<MeshCollider>()); }
            for (int k = 0; k < _bodies.Count; k++)
            {
                MeshCollider body = _bodies[k]; if (k >= n) { body.enabled = false; continue; } Stone s = _stones[_close[k].stone]; Transform t = body.transform; if (body.enabled && body.sharedMesh == _shapes[s.Shape].Body && t.localPosition == s.At) continue; t.localPosition = s.At; t.localRotation = s.Turn; t.localScale = s.Size; body.sharedMesh = _shapes[s.Shape].Body; body.enabled = true;
            }
            Physics.SyncTransforms();
        }

#if UNITY_EDITOR
        /// <summary>For tests and the importer's checks.</summary>
        public IReadOnlyList<Stone> Stones => _stones;
#endif
    }
}
