using UnityEngine;

namespace OpenWorld.People
{
    /// <summary>The music a drummer plays to: whoever plays it knows its beats.</summary>
    public abstract class Beats : MonoBehaviour
    {
        /// <summary>For a hand that takes every n-th beat, from the given one: seconds since its last stroke, seconds to its next, and how hard that one is
        /// (0 to 1). False when nobody plays.</summary>
        public abstract bool Beat(int every, int from, float least, out float since, out float until, out float force);
    }
}
