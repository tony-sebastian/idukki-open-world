using OpenWorld.Rules.OnFoot;
using UnityEngine;

namespace OpenWorld.Player
{
    /// <summary>What the parts of the man on foot share: his body in the world, what he is about, and how fast he goes.</summary>
    sealed class ManAfoot
    {
        public CharacterController Body { get; }
        public Transform It { get; }
        public Afoot Course { get; }

        /// <summary>Metres a second, by what he did and what stood in his way.</summary>
        public Vector3 Velocity { get; set; }

        /// <summary>From now on he goes up at this speed, in metres a second; along the ground as before.</summary>
        public void Rises(float speed) => Velocity = new Vector3(Velocity.x, speed, Velocity.z);

        public ManAfoot(CharacterController body, Afoot course)
        {
            Body = body;
            It = body.transform;
            Course = course;
        }

        /// <summary>His speed along the ground.</summary>
        public Vector3 Flat => new Vector3(Velocity.x, 0f, Velocity.z);

        /// <summary>The way he is pushed, or, when he is not, the way he faces.</summary>
        public Vector3 Ahead(Vector3 way) => way.sqrMagnitude > 0.01f ? way.normalized : It.forward;

        /// <summary>Puts him somewhere. A CharacterController that is on puts its owner back where it last was.</summary>
        public void Place(Vector3 position)
        {
            bool was = Body.enabled;
            Body.enabled = false;
            It.position = position;
            Body.enabled = was;
        }
    }
}
