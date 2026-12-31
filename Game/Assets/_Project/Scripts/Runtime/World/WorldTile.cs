using System.Collections.Generic;
using UnityEngine;

namespace Idukki.World
{
    /// <summary>One square of the world, as a scene of its own: loaded while the player is near (<see cref="WorldStreamer"/>). Knows its place and carries its piece of the small map.</summary>
    public sealed class WorldTile : MonoBehaviour
    {
        public static readonly List<WorldTile> Loaded = new List<WorldTile>();

        /// <summary>Goes up whenever a tile comes or goes.</summary>
        public static int Version { get; private set; }

        [SerializeField]
        int _x,
            _z;

        [SerializeField]
        Vector2 _corner;

        [SerializeField]
        float _size;

        [SerializeField]
        Texture2D _map;

        public int X => _x;
        public int Z => _z;
        public Vector2 Corner => _corner;
        public float Size => _size;
        public Texture2D Map => _map;

        public void Configure(int x, int z, Vector2 corner, float size, Texture2D map)
        {
            _x = x;
            _z = z;
            _corner = corner;
            _size = size;
            _map = map;
        }

        void OnEnable()
        {
            Loaded.Add(this);
            Version++;
        }

        void OnDisable()
        {
            Loaded.Remove(this);
            Version++;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            Loaded.Clear();
            Version = 0;
        }
    }
}
