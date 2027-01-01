using System.Collections.Generic;
using Idukki.Rules.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Idukki.World
{
    /// <summary>
    /// A small terrain with nothing but the trees of one cell. The engine goes through every tree of a terrain in each picture, however far off it is
    /// and whatever the tree distance
    /// says; so the ground itself draws none, and only the cells near him are handed to a few of these.
    /// </summary>
    public sealed partial class TreeHolder
    {
        const float Further = 6f; // than the last of them is seen; what is beyond is not even looked at by the chip

        [AutoStaticsCleanup]
        static float s_seenTo = 110f;

        [AutoStaticsCleanup]
        static readonly HashSet<Terrain> s_all = new HashSet<Terrain>();

        readonly Terrain _terrain;
        readonly TerrainData _data;

        /// <summary>A holder for the trees of this ground.</summary>
        public TreeHolder(Terrain ground, Transform under)
        {
            TerrainData all = ground.terrainData;
            _data = new TerrainData
            {
                name = "Trees Close By",
                heightmapResolution = 33,
                size = new Vector3(TreeCells.Side, all.size.y, TreeCells.Side),
                treePrototypes = all.treePrototypes,
            };
            var go = new GameObject("Trees Close By") { layer = ground.gameObject.layer };
            go.SetActive(false);
            go.transform.SetParent(under, false);
            _terrain = go.AddComponent<Terrain>();
            _terrain.terrainData = _data;
            _terrain.drawHeightmap = false;
            _terrain.treeDistance = s_seenTo + Further;
            _terrain.allowAutoConnect = false;
            _terrain.shadowCastingMode = ground.shadowCastingMode;
            _terrain.renderingLayerMask = ground.renderingLayerMask;
            _terrain.preserveTreePrototypeLayers = ground.preserveTreePrototypeLayers;
            _terrain.treeLODBiasMultiplier = ground.treeLODBiasMultiplier;
            _terrain.detailObjectDistance = 0f;
            s_all.Add(_terrain);
        }

        /// <summary>As far as this there are trees of their own.</summary>
        public static void SeenTo(float metres)
        {
            s_seenTo = metres;
            foreach (Terrain holder in s_all)
            {
                holder.treeDistance = metres + Further;
            }
        }

        /// <summary>Takes these out of a list of terrains: they are not ground.</summary>
        public static void LeaveOut(List<Terrain> terrains)
        {
            if (s_all.Count > 0)
            {
                terrains.RemoveAll(s_all.Contains);
            }
        }

        /// <summary>Takes up the trees of a cell: those from one number to another of the ground's.</summary>
        public void Fill(TerrainData ground, int column, int row, int from, int to)
        {
            Vector3 size = ground.size;
            var trees = new TreeInstance[to - from];
            for (int i = from; i < to; i++)
            {
                TreeInstance tree = ground.GetTreeInstance(i);
                Vector3 at = tree.position;
                tree.position = new Vector3(at.x * size.x / TreeCells.Side - column, at.y, at.z * size.z / TreeCells.Side - row);
                trees[i - from] = tree;
            }

            _data.SetTreeInstances(trees, false);
            _terrain.transform.localPosition = new Vector3(column * TreeCells.Side, 0f, row * TreeCells.Side);
            _terrain.gameObject.SetActive(true);
        }

        public void Empty()
        {
            if (_terrain)
            {
                _terrain.gameObject.SetActive(false);
            }
        }

        public void Destroy()
        {
            s_all.Remove(_terrain);
            if (_terrain)
            {
                Object.Destroy(_terrain.gameObject);
            }

            Object.Destroy(_data);
        }
    }
}
