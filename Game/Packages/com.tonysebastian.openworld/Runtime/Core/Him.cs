using OpenWorld.Rules.People;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OpenWorld.Core
{
    /// <summary>
    /// What the parts below the player may know of him and do to him: the world, the vehicles and the people of the village need where he is, not who keeps his
    /// controls and cameras. Who has more to ask stands above him and has the PlayerSession handed to it.
    /// </summary>
    public interface IHim
    {
        /// <summary>Where he is, in a vehicle or out of it.</summary>
        Vector3 At { get; }

        bool OnFoot { get; }

        /// <summary>The vehicle he drives or rides in; none on foot.</summary>
        Transform In { get; }

        /// <summary>His outline, for what must not push him about.</summary>
        CharacterController Outline { get; }

        bool IsDown { get; }

        /// <summary>How fast he moves by himself.</summary>
        Vector3 Velocity { get; }

        /// <summary>A vehicle meets him on foot: whether it throws him.</summary>
        /// <param name="itsSpeed">As fast as it goes.</param>
        /// <param name="straight">How much of that goes straight at him.</param>
        bool IsRunInto(Vector3 itsSpeed, float straight);

        void Hurt(float harm);

        /// <summary>Struck by somebody who stands there.</summary>
        void Struck(Vector3 from, BodyPart part, float harm);
    }

    /// <summary>Where the parts below find him. He says himself when he is there and when he is gone.</summary>
    public static partial class Him
    {
        /// <summary>None in the editor, in a picture of one thing alone, and before the world is there.</summary>
        [AutoStaticsCleanup]
        public static IHim Here { get; private set; }

        public static void IsHere(IHim he) => Here = he;

        public static void IsGone(IHim he) => Here = Here == he ? null : Here;

        /// <summary>He is at the wheel of this one.</summary>
        public static bool Drives(Component vehicle) => vehicle && Here != null && Here.In == vehicle.transform;
    }
}
