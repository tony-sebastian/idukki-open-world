using System.Collections.Generic;
using OpenWorld.Rules.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace OpenWorld.World
{
    /// <summary>
    /// The trees of a square of the world. Those in cells near him are drawn one by one (<see cref="NearTrees"/>), all others as cards in stretches
    /// of forest, one shape each
    /// (shader Idukki/FarForest, made by the importer's FarForestBaker). Which cell is near is looked at when he has gone some metres, for all
    /// squares and the shader at once.
    /// </summary>
    public sealed partial class FarForest : MonoBehaviour
    {
        static readonly int BallId = Shader.PropertyToID("_IdukkiForestBall");
        static readonly int ReachId = Shader.PropertyToID("_IdukkiForestReach");
        static readonly int RangeId = Shader.PropertyToID("_IdukkiForestRange");
        static readonly int EyeId = Shader.PropertyToID("_IdukkiTreesEye");

        [AutoStaticsCleanup]
        static readonly List<FarForest> s_all = new List<FarForest>();

        [AutoStaticsCleanup]
        static readonly List<(Terrain Ground, int From, int To)> s_near = new List<(Terrain Ground, int From, int To)>();

        [AutoStaticsCleanup]
        static NearTrees s_trees;

        [AutoStaticsCleanup]
        static FarTrees s_cards;

        [AutoStaticsCleanup]
        static Vector3 s_he;

        [AutoStaticsCleanup]
        static float s_from = 110f;

        [AutoStaticsCleanup]
        static float s_to = 2500f;

        [AutoStaticsCleanup]
        static float s_blends = 900f;

        [AutoStaticsCleanup]
        static Vector3 s_eye;

        [AutoStaticsCleanup]
        static bool s_again = true;

        [SerializeField]
        Terrain _ground;

        [SerializeField]
        Mesh[] _stretches = System.Array.Empty<Mesh>();

        [SerializeField]
        Material _look;

        [SerializeField]
        float[] _lowest = System.Array.Empty<float>(); // of the land, piece by piece (Rules/World/BehindLand)

        [SerializeField]
        Vector4[] _ball = System.Array.Empty<Vector4>();

        [SerializeField]
        Vector4[] _reach = System.Array.Empty<Vector4>();

        [SerializeField]
        int[] _firstOfCell = System.Array.Empty<int>(); // the ground's trees lie cell after cell; one more at the end

        readonly HashSet<FarStretch> _mine = new HashSet<FarStretch>();
        LowestLand _land;
        TreeCell[] _held = System.Array.Empty<TreeCell>();

        /// <summary>With which number of the ground's trees each cell begins; one more at the end.</summary>
        public IReadOnlyList<int> FirstOfCell => _firstOfCell;

        /// <summary>How many cells have their trees drawn one by one now.</summary>
        public int CellsNear
        {
            get
            {
                int near = 0;
                foreach (TreeCell cell in _held)
                {
                    near += cell != null ? 1 : 0;
                }

                return near;
            }
        }

        public void Configure(Terrain ground, int[] firstOfCell, float[] lowest)
        {
            _ground = ground;
            _firstOfCell = firstOfCell;
            _lowest = lowest;
        }

        /// <summary>Its stretches of cards, and how all of them look.</summary>
        public void Configure(Mesh[] stretches, Material look, Vector4[] ball, Vector4[] reach)
        {
            _stretches = stretches;
            _look = look;
            _ball = ball;
            _reach = reach;
        }

        /// <summary>How far off the trees are at least drawn one by one, and how far they are drawn at all.</summary>
        /// <param name="blends">Up to here a card goes softly from one of its pictures to the next; further off the step is too small to be seen.</param>
        public static void Reach(float from, float to, float blends)
        {
            s_blends = blends;
            s_from = from + TreeCells.Step;
            s_to = to;
            Shader.SetGlobalVector(RangeId, new Vector4(s_from, to, blends, 0f));
            s_again = true;
        }

        /// <summary>As far as this there are trees of their own; each goes over to its card a little before.</summary>
        public static float TreesTo => s_from - TreeCells.Step;

        /// <summary>The cells whose trees are drawn one by one now: of which ground, and from which of its trees to which.</summary>
        public static IReadOnlyList<(Terrain Ground, int From, int To)> NearCells => s_near;

        /// <summary>The tree distance for a ground: none where its trees are drawn here.</summary>
        public static float LeftToTheGround(Terrain ground, float distance)
        {
            foreach (FarForest forest in s_all)
            {
                if (ReferenceEquals(forest._ground, ground))
                {
                    return 0f;
                }
            }

            return distance;
        }

        void OnEnable()
        {
            s_all.Add(this);
            s_trees ??= new NearTrees();
            s_cards ??= new FarTrees();
            RenderPipelineManager.beginCameraRendering += DrawNear;
            Shader.SetGlobalVectorArray(BallId, _ball);
            Shader.SetGlobalVectorArray(ReachId, _reach);
            Shader.SetGlobalVector(RangeId, new Vector4(s_from, s_to, s_blends, 0f));
            _held = new TreeCell[Mathf.Max(_firstOfCell.Length - 1, 0)];
            _ground.treeDistance = 0f;
            Vector3 corner = transform.position;
            _land = new LowestLand(_lowest, corner.x, corner.z, _ground.terrainData.size.x);
            foreach (Mesh stretch in _stretches)
            {
                _mine.Add(new FarStretch(stretch, corner));
            }

            s_cards.Add(_land, _mine);
            s_again = true;
        }

        void OnDisable()
        {
            s_all.Remove(this);
            RenderPipelineManager.beginCameraRendering -= DrawNear;
            for (int cell = 0; cell < _held.Length; cell++)
            {
                LetGo(cell);
            }

            s_cards.Remove(_land, _mine);
            _mine.Clear();

            if (s_all.Count == 0)
            {
                s_trees.Destroy();
                s_trees = null;
            }
        }

        // The first of them draws those of all. Where an eye looks, and which shapes are small enough for it, is asked when its picture begins.
        void DrawNear(ScriptableRenderContext context, Camera eye)
        {
            bool looksHere = (eye.cullingMask & (1 << gameObject.layer)) != 0 && eye.cameraType != CameraType.Preview;
            if (looksHere && s_all[0] == this)
            {
                s_trees.Draw(eye, gameObject.layer);
                s_cards.Draw(eye, _look, s_he, s_to, gameObject.layer);
            }
        }

        // The first of them looks for all. Where he is, the shaders are told with every picture; which cells are near is looked at after some metres.
        void Update()
        {
            if (s_all[0] != this)
            {
                return;
            }

            Camera eye = Camera.main;
            if (!eye)
            {
                return;
            }

            Vector3 at = eye.transform.position;
            s_he = at;
            s_cards.Ask(at);
            Shader.SetGlobalVector(EyeId, new Vector4(at.x, at.y, at.z, TreesTo));
            if (!s_again && (at - s_eye).sqrMagnitude < TreeCells.Step * TreeCells.Step)
            {
                return;
            }

            s_again = false;
            s_eye = at;
            foreach (FarForest forest in s_all)
            {
                forest.Arrange(at);
            }
        }

        void Arrange(Vector3 eye)
        {
            Vector3 from = eye - transform.position;
            int across = TreeCells.Across(_ground.terrainData.size.x);
            for (int cell = 0; cell < _held.Length; cell++)
            {
                if (_held[cell] != null && !TreeCells.Near(from.x, from.z, cell % across, cell / across, s_from))
                {
                    LetGo(cell);
                }
            }

            for (int cell = 0; cell < _held.Length; cell++)
            {
                int trees = _firstOfCell[cell + 1] - _firstOfCell[cell];
                if (trees > 0 && _held[cell] == null && TreeCells.Near(from.x, from.z, cell % across, cell / across, s_from))
                {
                    _held[cell] = s_trees.Add(_ground, _firstOfCell[cell], _firstOfCell[cell + 1]);
                    s_near.Add((_ground, _firstOfCell[cell], _firstOfCell[cell + 1]));
                }
            }
        }

        void LetGo(int cell)
        {
            if (_held[cell] == null)
            {
                return;
            }

            s_trees.Remove(_held[cell]);
            _held[cell] = null;
            s_near.Remove((_ground, _firstOfCell[cell], _firstOfCell[cell + 1]));
        }
    }
}
