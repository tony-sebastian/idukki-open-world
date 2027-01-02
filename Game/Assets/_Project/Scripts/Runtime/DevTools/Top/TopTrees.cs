using System.Collections.Generic;
using OpenWorld.Rules.World;
using OpenWorld.World;
using UnityEngine;

namespace Idukki.DevTools
{
    /// <summary>
    /// Every tree near him as a dot over the view from above: in which shape it is drawn with this picture, or that it is only kept ready. Worked out
    /// with the engine's own rule from the eye he plays with.
    /// </summary>
    sealed class TopTrees
    {
        const int Points = 256;
        const int KeepsCells = 400;

        /// <summary>What a tree is at the moment; the order of <see cref="Colours"/> and of <see cref="Counted"/>.</summary>
        public enum Now
        {
            Whole,
            Simpler,
            Flat,
            Ready,
        }

        public static readonly Color32[] Colours =
        {
            new Color32(120, 255, 90, 255),
            new Color32(255, 222, 60, 255),
            new Color32(255, 130, 40, 255),
            new Color32(150, 160, 175, 150),
        };

        static readonly Color32 Clear = new Color32(0, 0, 0, 0);

        readonly Color32[] _points = new Color32[Points * Points];
        readonly Plane[] _sides = new Plane[6];
        readonly Dictionary<(Terrain Ground, int From), Tree[]> _cells = new Dictionary<(Terrain Ground, int From), Tree[]>();
        readonly Dictionary<GameObject, Kind> _kinds = new Dictionary<GameObject, Kind>();

        sealed class Tree
        {
            public Now Last { get; set; } = Now.Ready;
            public bool Card { get; set; } = true;
            public Vector3 At { get; set; }
            public float Scale { get; set; }
            public Kind Kind { get; set; }
        }

        sealed class Kind
        {
            public float[] Until { get; set; }
            public float Size { get; set; }
            public Vector3 Middle { get; set; }
        }

        public Texture2D Picture { get; } =
            new Texture2D(Points, Points, TextureFormat.RGBA32, false)
            {
                name = "Trees from above",
                hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Point,
            };

        /// <summary>How many trees are so, in the order of <see cref="Now"/>.</summary>
        public int[] Counted { get; } = new int[4];

        /// <summary>Trees in his view that have another shape than at the last look.</summary>
        public int Changed { get; private set; }

        /// <summary>Trees that went over from the forest's card to a tree of their own, or back, since the last look.</summary>
        public int Came { get; private set; }

        public void Destroy() => Object.Destroy(Picture);

        /// <param name="his">The eye he plays with.</param>
        /// <param name="across">Metres from one side of the picture to the other.</param>
        public void Draw(Camera his, float across)
        {
            System.Array.Fill(_points, Clear);
            System.Array.Clear(Counted, 0, Counted.Length);
            Changed = Came = 0;
            GeometryUtility.CalculateFrustumPlanes(his, _sides);
            if (_cells.Count > KeepsCells)
            {
                _cells.Clear();
            }

            foreach ((Terrain ground, int from, int to) in FarForest.NearCells)
            {
                Vector3 corner = ground.transform.position;
                Tree[] trees = TreesOf(ground, from, to);
                foreach (Tree tree in trees)
                {
                    Put(tree, corner + tree.At, his, across);
                }
            }

            Picture.SetPixels32(_points);
            Picture.Apply(false);
        }

        void Put(Tree tree, Vector3 foot, Camera his, float across)
        {
            float size = tree.Kind.Size * tree.Scale;
            Vector3 middle = foot + tree.Kind.Middle * tree.Scale;
            Vector3 eye = his.transform.position;
            bool card = TreeCells.CardShare(new Vector2(foot.x - eye.x, foot.z - eye.z).magnitude, FarForest.TreesTo) >= 0.5f;
            Came += card != tree.Card ? 1 : 0;
            tree.Card = card;
            Now now = Now.Ready;
            if (GeometryUtility.TestPlanesAABB(_sides, new Bounds(middle, Vector3.one * size)))
            {
                float height = SeenShape.Height(size, Vector3.Distance(eye, middle), his.fieldOfView, QualitySettings.lodBias);
                int shape = SeenShape.Of(height, tree.Kind.Until);
                now = card || shape == SeenShape.None ? Now.Flat : (Now)Mathf.Min(shape, (int)Now.Flat);
            }

            Counted[(int)now]++;
            Changed += now != tree.Last && now != Now.Ready && tree.Last != Now.Ready ? 1 : 0;
            tree.Last = now;
            int column = Mathf.FloorToInt(((foot.x - eye.x) / across + 0.5f) * Points);
            int row = Mathf.FloorToInt(((foot.z - eye.z) / across + 0.5f) * Points);
            if (column < 1 || row < 1 || column >= Points || row >= Points)
            {
                return;
            }

            int point = row * Points + column;
            _points[point] = _points[point - 1] = _points[point - Points] = _points[point - Points - 1] = Colours[(int)now];
        }

        Tree[] TreesOf(Terrain ground, int from, int to)
        {
            if (_cells.TryGetValue((ground, from), out Tree[] trees))
            {
                return trees;
            }

            TerrainData data = ground.terrainData;
            TreePrototype[] kinds = data.treePrototypes;
            trees = new Tree[to - from];
            for (int i = 0; i < trees.Length; i++)
            {
                TreeInstance tree = data.GetTreeInstance(from + i);
                trees[i] = new Tree
                {
                    At = Vector3.Scale(tree.position, data.size),
                    Scale = tree.heightScale,
                    Kind = KindOf(kinds[tree.prototypeIndex].prefab),
                };
            }

            _cells[(ground, from)] = trees;
            return trees;
        }

        Kind KindOf(GameObject prefab)
        {
            if (_kinds.TryGetValue(prefab, out Kind kind))
            {
                return kind;
            }

            var group = prefab.GetComponent<LODGroup>();
            kind = new Kind
            {
                Until = System.Array.ConvertAll(group.GetLODs(), shape => shape.screenRelativeTransitionHeight),
                Size = group.size,
                Middle = group.localReferencePoint,
            };
            _kinds[prefab] = kind;
            return kind;
        }
    }
}
