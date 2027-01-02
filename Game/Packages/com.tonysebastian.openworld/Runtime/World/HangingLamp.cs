using System.Collections.Generic;
using OpenWorld.Rules.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>A lamp that hangs in a shop: its glass glows with the others of its kind, and the nearest ones really give light (World/NightLights).</summary>
    public sealed class HangingLamp : MonoBehaviour
    {
        [NoAutoStaticsCleanup]
        public static readonly List<HangingLamp> All = new List<HangingLamp>();

        [SerializeField]
        LampKind _kind;

        public LampKind Kind => _kind;

        public void Configure(LampKind kind) => _kind = kind;

        void OnEnable() => All.Add(this);

        void OnDisable() => All.Remove(this);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => All.Clear();
    }
}
