using System;
using System.Threading.Tasks;
using Idukki.Rules.Dress;
using Unity.Collections;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.People
{
    /// <summary>
    /// Plays the folding of the mundu and its letting down on a man: his bones and the cloth in his hands, both from one recording. When it
    /// begins, how long it takes and what ends it is a rule (<see cref="Folding"/>); this only shows it.
    /// </summary>
    [DefaultExecutionOrder(40)] // after his clip and his feet have been placed for the frame
    public sealed partial class MunduMovement : MonoBehaviour
    {
        const float BlendSeconds = 0.20f;
        static readonly int s_cull = Shader.PropertyToID("_Cull");

        [NoAutoStaticsCleanup] // read once from the disk, the same for every game
        static Task<ClothRecording> s_reading; // one recording for all men, unpacked beside the game while the world loads

        [SerializeField]
        TextAsset _recording;

        [SerializeField]
        SkinnedMeshRenderer _likeThis;

        [SerializeField]
        SkinnedMeshRenderer _body;

        [SerializeField]
        float _girth = 1f;

        Wearing _wearing;
        ClothRecording _read;
        Transform[] _bones;
        Quaternion[] _rest;
        Quaternion[] _turns;
        NativeArray<ClothRecording.Corner> _corners;
        Mesh _mesh;
        MeshRenderer _cloth;
        Material _stuff;
        float _weight;
        Transform _hips;
        Vector3 _hipsAtRest;

        /// <param name="recording">MunduMoves.bytes.</param><param name="likeThis">A mundu he has: the moving cloth is of the same stuff.</param><param
        /// name="body">His skin: it knows how his bones lie at rest.</param>
        public void Configure(TextAsset recording, SkinnedMeshRenderer likeThis, SkinnedMeshRenderer body)
        {
            _recording = recording;
            _likeThis = likeThis;
            _body = body;
        }

        /// <summary>He is so much broader than the man the recording was made on.</summary>
        public void Widen(float girth) => _girth = girth;

        /// <summary>What his hands are doing with it, from the rules.</summary>
        public void Follow(Wearing wearing) => _wearing = wearing;

        void Awake()
        {
            byte[] file = _recording.bytes;
            s_reading ??= Task.Run(() => new ClothRecording(file));
        }

        void OnDestroy()
        {
            if (_corners.IsCreated)
            {
                _corners.Dispose();
            }

            if (_mesh)
            {
                Destroy(_mesh);
            }

            if (_stuff)
            {
                Destroy(_stuff);
            }
        }

        void LateUpdate()
        {
            bool going = _wearing != null && _wearing.Movement.Going;
            _weight = Mathf.MoveTowards(_weight, going ? 1f : 0f, Time.deltaTime / BlendSeconds);
            if (going && _read == null)
            {
                Prepare(s_reading.Result);
            }

            if (_cloth)
            {
                _cloth.enabled = going;
            }

            if (_weight <= 0f || _read == null)
            {
                return;
            }

            Folding movement = _wearing.Movement;
            Pose(movement.Up, _wearing.HasShirt, movement.Part);
            if (going)
            {
                Drape(movement.Up, _wearing.HasShirt, movement.Part, _wearing.Shown.ShirtOut);
            }
        }

        /// <summary>One moment of it, outside the game: for the pictures he is judged by.</summary>
        public void ShowAt(bool up, bool shirt, float part)
        {
            if (_read == null)
            {
                Prepare(new ClothRecording(_recording.bytes));
            }

            _weight = 1f;
            Pose(up, shirt, part);
            Drape(up, shirt, part);
        }

        void Prepare(ClothRecording recording)
        {
            _read = recording;
            _turns = new Quaternion[recording.Bones.Length];
            _bones = new Transform[recording.Bones.Length];
            _rest = new Quaternion[recording.Bones.Length];
            Transform[] his = _body.bones;
            Matrix4x4[] bind = _body.sharedMesh.bindposes;
            Quaternion skin = Quaternion.Inverse(transform.rotation) * _body.transform.rotation;
            for (int i = 0; i < _bones.Length; i++)
            {
                int at = System.Array.FindIndex(his, bone => bone && bone.name == recording.Bones[i]);
                if (at < 0)
                {
                    continue;
                }

                _bones[i] = his[at];
                _rest[i] = skin * bind[at].inverse.rotation;
            }

            // The cloth was made round hips that stand straight over his feet. His own clips carry them a little to one side, and that hip came through all he
            // wears.
            int hips = System.Array.FindIndex(his, bone => bone && bone.name.EndsWith("Hips", StringComparison.Ordinal));
            _hips = his[hips];
            _hipsAtRest = transform.InverseTransformPoint(_body.transform.TransformPoint(bind[hips].inverse.GetPosition()));

            MakeCloth();
        }

        void Pose(bool up, bool shirt, float part)
        {
            _read.Turns(up, shirt, part, _turns);
            _hips.position = Vector3.Lerp(_hips.position, transform.TransformPoint(_hipsAtRest), _weight);
            for (int i = 0; i < _bones.Length; i++)
            {
                if (!_bones[i])
                {
                    continue;
                }

                Quaternion goal = transform.rotation * _turns[i] * _rest[i];
                _bones[i].rotation = Quaternion.Slerp(_bones[i].rotation, goal, _weight);
            }
        }

        void Drape(bool up, bool shirt, float part, bool covered = false)
        {
            _read.Cloth(up, shirt, part, _girth, _corners, covered);
            _mesh.SetVertexBufferData(
                _corners,
                0,
                0,
                _corners.Length,
                0,
                MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds
            );
        }

        void MakeCloth()
        {
            int columns = _read.Columns;
            int rows = _read.Rows;
            _corners = new NativeArray<ClothRecording.Corner>(2 * columns * rows, Allocator.Persistent);
            _mesh = new Mesh { name = "Mundu in his hands", indexFormat = IndexFormat.UInt32 };
            _mesh.MarkDynamic();
            _mesh.SetVertexBufferParams(
                2 * columns * rows,
                new VertexAttributeDescriptor(VertexAttribute.Position),
                new VertexAttributeDescriptor(VertexAttribute.Normal),
                new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.Float32, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2, 1)
            );
            _mesh.SetVertexBufferData(Picture(columns, rows), 0, 0, 2 * columns * rows, 1);
            _mesh.SetTriangles(Triangles(columns, rows), 0, false);
            _mesh.bounds = new Bounds(Vector3.up * 0.6f, new Vector3(2f, 1.6f, 2f));
            var child = new GameObject("MunduMoving") { layer = gameObject.layer };
            child.transform.SetParent(transform, false);
            child.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _cloth = child.AddComponent<MeshRenderer>();
            _stuff = new Material(_likeThis.sharedMaterial);
            _stuff.SetFloat(s_cull, (float)CullMode.Back); // both sides are there, each with its own light
            _cloth.sharedMaterial = _stuff;
        }

        // The picture is the whole cloth spread out: once round from the inner end to the outer, from the waist at its top to the hem.
        static Vector2[] Picture(int columns, int rows)
        {
            int side = columns * rows;
            var places = new Vector2[2 * side];
            for (int i = 0; i < places.Length; i++)
            {
                places[i] = new Vector2(i % side / rows / (columns - 1f), 1f - i % rows / (rows - 1f));
            }

            return places;
        }

        static int[] Triangles(int columns, int rows)
        {
            var corners = new int[(columns - 1) * (rows - 1) * 12];
            int inner = columns * rows;
            int n = 0;
            for (int c = 0; c < columns - 1; c++)
            {
                for (int r = 0; r < rows - 1; r++)
                {
                    int i = c * rows + r;
                    corners[n++] = i;
                    corners[n++] = i + 1;
                    corners[n++] = i + rows;
                    corners[n++] = i + rows;
                    corners[n++] = i + 1;
                    corners[n++] = i + rows + 1;
                    corners[n++] = inner + i;
                    corners[n++] = inner + i + rows;
                    corners[n++] = inner + i + 1;
                    corners[n++] = inner + i + rows;
                    corners[n++] = inner + i + rows + 1;
                    corners[n++] = inner + i + 1;
                }
            }

            return corners;
        }
    }
}
