using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>A lamp on a pole by the road. Its head glows with the rest (World/NightLights), and the nearest ones really give light.</summary>
    public sealed class StreetLamp : MonoBehaviour
    {
        [NoAutoStaticsCleanup]
        public static readonly List<StreetLamp> All = new List<StreetLamp>();

        [SerializeField]
        Vector3 _head;

        /// <summary>Where the light comes from.</summary>
        public Vector3 Head => transform.TransformPoint(_head);

        public void Configure(Vector3 head) => _head = head;

        void OnEnable() => All.Add(this);

        void OnDisable() => All.Remove(this);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => All.Clear();
    }
}
