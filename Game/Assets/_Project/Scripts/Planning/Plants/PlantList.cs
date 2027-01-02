using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Planning
{
    /// <summary>A tree, a shrub or a plant as it is to stand.</summary>
    public readonly struct Plant
    {
        public Plant(string kind, Vector2 at, float tall, float wide, float turned)
        {
            Kind = kind;
            At = at;
            Tall = tall;
            Wide = wide;
            Turned = turned;
        }

        public string Kind { get; }

        /// <summary>Metres of the window.</summary>
        public Vector2 At { get; }

        /// <summary>How tall and how wide, against its model.</summary>
        public float Tall { get; }
        public float Wide { get; }

        /// <summary>In radians.</summary>
        public float Turned { get; }
    }

    /// <summary>
    /// What is being planted. All chance comes from one seeded sequence, so the same world grows the same forest: adding, removing or reordering a
    /// <see cref="Chance"/> moves every plant after it.
    /// </summary>
    public sealed class PlantList
    {
        const int Seed = 4711;
        readonly WorldWindow _build;
        readonly System.Random _random;
        readonly List<Plant> _plants = new List<Plant>();

        public PlantList(WorldWindow build)
        {
            _build = build;
            _random = new System.Random(Seed + build.TileX * 131 + build.TileZ * 7919);
        }

        public IReadOnlyList<Plant> All => _plants;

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
            float tall = Mathf.Lerp(smallest, largest, Chance());
            if (!_build.Owns(p))
            {
                return;
            }

            float wide = tall * Mathf.Lerp(0.9f, 1.1f, Chance());
            _plants.Add(new Plant(kind, p, tall, wide, turned ?? Chance() * Mathf.PI * 2f));
        }
    }
}
