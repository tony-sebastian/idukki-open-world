using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>A shelter where buses stop.</summary>
    public sealed class BusStop : MonoBehaviour
    {
        [NoAutoStaticsCleanup]
        public static readonly List<BusStop> All = new List<BusStop>();

        void OnEnable() => All.Add(this);

        void OnDisable() => All.Remove(this);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => All.Clear();
    }
}
