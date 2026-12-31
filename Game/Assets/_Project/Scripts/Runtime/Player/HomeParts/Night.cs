using System.Collections;
using Idukki.Rules.Home;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>The screen goes dark while he sleeps or is taken somewhere, and light again (Rules/Home/Darkness).</summary>
    sealed class Night
    {
        /// <summary>1 while it is quite dark.</summary>
        public float Dark { get; private set; }

        public IEnumerator Falls()
        {
            for (Dark = Darkness.Begins; Dark < 1f; Dark = Darkness.Darker(Dark, Time.deltaTime))
            {
                yield return null;
            }
        }

        public IEnumerator Lifts()
        {
            for (; Dark > 0f; Dark = Darkness.Lighter(Dark, Time.deltaTime))
            {
                yield return null;
            }
        }
    }
}
