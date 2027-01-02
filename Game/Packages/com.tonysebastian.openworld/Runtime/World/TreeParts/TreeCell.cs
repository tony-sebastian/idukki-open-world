using System;
using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>The trees of a cell near him, where they stand in the world.</summary>
    sealed class TreeCell
    {
        readonly Tree[] _trees;

        /// <param name="from">The first of the ground's trees that belongs to it.</param>
        /// <param name="to">The first that does not any more.</param>
        public TreeCell(Terrain ground, int from, int to, Func<GameObject, TreeKind> kindOf)
        {
            TerrainData data = ground.terrainData;
            TreePrototype[] kinds = data.treePrototypes;
            Vector3 corner = ground.transform.position;
            Vector3 size = data.size;
            _trees = new Tree[to - from];
            for (int i = 0; i < _trees.Length; i++)
            {
                TreeInstance tree = data.GetTreeInstance(from + i);
                _trees[i] = new Tree(tree, corner + Vector3.Scale(tree.position, size), kindOf(kinds[tree.prototypeIndex].prefab));
                var room = new Bounds(_trees[i].Middle, Vector3.one * (_trees[i].Reach * 2f));
                if (i == 0)
                {
                    Box = room;
                }
                else
                {
                    Bounds box = Box;
                    box.Encapsulate(room);
                    Box = box;
                }
            }
        }

        public ReadOnlySpan<Tree> Trees => _trees;

        /// <summary>The room that all of them take.</summary>
        public Bounds Box { get; private set; }

        public readonly struct Tree
        {
            public Tree(in TreeInstance tree, Vector3 foot, TreeKind kind)
            {
                Kind = kind;
                Foot = foot;
                Scale = tree.heightScale;
                At = Matrix4x4.TRS(
                    foot,
                    Quaternion.AngleAxis(tree.rotation * Mathf.Rad2Deg, Vector3.up),
                    new Vector3(tree.widthScale, tree.heightScale, tree.widthScale)
                );
                Middle = kind.Middle(foot, Scale, out float reach);
                Reach = reach;
            }

            public TreeKind Kind { get; }
            public Matrix4x4 At { get; }
            public Vector3 Foot { get; }
            public Vector3 Middle { get; }
            public float Reach { get; }
            public float Scale { get; }
        }
    }
}
