using System;
using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>The names written on the large map: places, roads and rivers, each once, where the importer found room for it.</summary>
    public sealed class MapNames : MonoBehaviour
    {
        public enum Kind
        {
            Place,
            Road,
            Water,
            Spot,
            Important,
            Hidden,
        }

        [Serializable]
        public struct Entry
        {
            public string Name;
            public Vector2 At;
            public Kind What;
            public float Weight;
        }

        [SerializeField]
        Entry[] _entries = Array.Empty<Entry>();
        public Entry[] Entries => _entries;

        public void Configure(Entry[] entries) => _entries = entries;
    }
}
