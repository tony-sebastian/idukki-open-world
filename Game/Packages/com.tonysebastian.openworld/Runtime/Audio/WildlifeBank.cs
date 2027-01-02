using UnityEngine;

namespace OpenWorld.Audio
{
    /// <summary>The nature recordings: a set of calls for each of <see cref="WildlifeSpecies.All"/> (same order), and the background loops.</summary>
    public sealed class WildlifeBank : ScriptableObject
    {
        [System.Serializable]
        public struct Calls
        {
            public string Key;
            public AudioClip[] Clips;
        }

        public Calls[] Birds;
        public AudioClip Breeze;
        public AudioClip[] Insects;

        public int[] Counts() => System.Array.ConvertAll(Birds, b => b.Clips.Length);
    }
}
