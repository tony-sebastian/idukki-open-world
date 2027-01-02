using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>Something that lies in a square of the world and can leave it: a vehicle. It says itself when it is there.</summary>
    public interface IMovesAbout { }

    /// <summary>All of them that are in the world now.</summary>
    public static partial class MovesAbout
    {
        [AutoStaticsCleanup]
        static readonly List<Component> s_all = new List<Component>();

        public static IReadOnlyList<Component> All => s_all;

        public static void Came<T>(T it)
            where T : Component, IMovesAbout => s_all.Add(it);

        public static void Went<T>(T it)
            where T : Component, IMovesAbout => s_all.Remove(it);
    }
}
