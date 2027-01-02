using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OpenWorld.Core
{
    /// <summary>
    /// Named groups of short recordings (steps on tarmac, splashes, crashes), several of each. <see cref="Pick"/> never gives the same one twice
    /// running, because the ear notices at once. Built from the files in Audio/Effects by the importer.
    /// </summary>
    public sealed partial class SoundSet : ScriptableObject
    {
        [Serializable]
        public sealed class Group
        {
            public string Name;
            public AudioClip[] Clips;

            [NonSerialized]
            public int Last = -1;
        }

        public Group[] Groups = Array.Empty<Group>();

        [AutoStaticsCleanup]
        public static SoundSet Instance { get; internal set; }

        public Group Find(string name)
        {
            foreach (Group g in Groups)
            {
                if (g.Name == name)
                {
                    return g;
                }
            }

            return null;
        }

        public AudioClip Pick(string name)
        {
            Group g = Find(name);
            if (g == null || g.Clips.Length == 0)
            {
                return null;
            }

            if (g.Clips.Length == 1)
            {
                return g.Clips[0];
            }

            int pick = UnityEngine.Random.Range(0, g.Clips.Length - (g.Last < 0 ? 0 : 1));
            if (g.Last >= 0 && pick >= g.Last)
            {
                pick++;
            }

            g.Last = pick;
            return g.Clips[pick];
        }
    }
}
