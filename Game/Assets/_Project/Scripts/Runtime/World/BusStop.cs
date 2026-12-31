using System.Collections.Generic;
using UnityEngine;

namespace Idukki.World
{
    /// <summary>A shelter where buses stop.</summary>
    public sealed class BusStop : MonoBehaviour
    {
        public static readonly List<BusStop> All = new List<BusStop>();

        void OnEnable() => All.Add(this);

        void OnDisable() => All.Remove(this);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => All.Clear();
    }
}
