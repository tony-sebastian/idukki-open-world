using System.Collections.Generic;
using Idukki.Planning;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class VegetationPlanter
    {
        /// <summary>
        /// Which tree stands at a point: only kinds that grow in Idukki, and each where it does. Round the houses coconut (not in the cold), arecanut,
        /// jackfruit, mango, banana, cocoa and murikku with pepper;
        /// along roads the trees planted for their flowers; on the cardamom hills karuna, red cedar, jackfruit, silver oak with pepper, anjili and fishtail
        /// palm; bamboo by the water; eucalyptus in blocks high up;
        /// rubber and teak in blocks low down.
        /// </summary>
        static string Kind(WorldBuild build, TreeList planter, Vector2 p, float house, byte cover, float height) =>
            new KindOfTree(build, planter, p, house, cover, height).Run();

        /// <summary>
        /// The trees being planted. All chance comes from one seeded sequence, so the same world grows the same forest: adding, removing or
        /// reordering a <see cref="Chance"/> moves every plant after it.
        /// </summary>
        sealed class TreeList
        {
            const int Seed = 4711;
            readonly WorldBuild _build;
            readonly System.Random _random;
            readonly Dictionary<string, int> _index = new Dictionary<string, int>();
            readonly List<TreeInstance> _trees = new List<TreeInstance>();

            public TreeList(WorldBuild build, List<VegetationFactory.Prototype> vegetation)
            {
                _build = build;
                _random = new System.Random(Seed + build.TileX * 131 + build.TileZ * 7919);
                var prototypes = new List<TreePrototype>();
                foreach (VegetationFactory.Prototype kind in vegetation)
                {
                    _index[kind.Name] = prototypes.Count;
                    prototypes.Add(new TreePrototype { prefab = kind.Prefab });
                    if (!kind.SolidPrefab)
                    {
                        continue;
                    }

                    _index[kind.Name + "_Solid"] = prototypes.Count;
                    prototypes.Add(new TreePrototype { prefab = kind.SolidPrefab });
                }
                build.Terrain.treePrototypes = prototypes.ToArray();
            }

            public float Chance() => (float)_random.NextDouble();

            public bool OnRoad(Vector2 p, float clearance)
            {
                HeightField ground = _build.Ground;
                int x = Mathf.Clamp(Mathf.RoundToInt(p.x / ground.Cx), 0, ground.Res - 1);
                int z = Mathf.Clamp(Mathf.RoundToInt(p.y / ground.Cz), 0, ground.Res - 1);
                return _build.Road.Covers(z, x, clearance);
            }

            public void Add(string kind, Vector2 p, float smallest, float largest, float? turned = null)
            {
                float scale = Mathf.Lerp(smallest, largest, Chance());
                if (!_build.Owns(p))
                {
                    return;
                }

                Rect core = _build.Core;
                _trees.Add(
                    new TreeInstance
                    {
                        position = new Vector3((p.x - core.x) / core.width, 0, (p.y - core.y) / core.height),
                        prototypeIndex = _index[kind],
                        widthScale = scale * Mathf.Lerp(0.9f, 1.1f, Chance()),
                        heightScale = scale,
                        rotation = turned ?? Chance() * Mathf.PI * 2f,
                        color = Color.white,
                        lightmapColor = Color.white,
                    }
                );
            }

            public int Finish()
            {
                _build.Terrain.SetTreeInstances(_trees.ToArray(), true);
                return _trees.Count;
            }
        }
    }
}
