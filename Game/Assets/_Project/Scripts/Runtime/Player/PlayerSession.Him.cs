using OpenWorld.Core;
using OpenWorld.Rules.People;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>What the world, the vehicles and the people of the village may know of him and do to him (Core/Him).</summary>
    public sealed partial class PlayerSession : IHim
    {
        Vector3 IHim.At => transform.position;
        bool IHim.OnFoot => Current == Mode.OnFoot;
        Transform IHim.In => Vehicle ? Vehicle.transform : null;
        CharacterController IHim.Outline => _body;
        bool IHim.IsDown => _health.IsDown;
        Vector3 IHim.Velocity => _walker.Velocity;

        bool IHim.IsRunInto(Vector3 itsSpeed, float straight) => _walker.IsRunInto(itsSpeed, straight);

        void IHim.Hurt(float harm) => _health.Damage(harm);

        void IHim.Struck(Vector3 from, BodyPart part, float harm) => _health.Strike(from, part, harm);
    }
}
