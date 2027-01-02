using OpenWorld.Rules.People;
using UnityEngine;

namespace OpenWorld.Vehicles
{
    /// <summary>Somebody on foot, as a vehicle meets him: what happens to him is his own to say.</summary>
    public interface ISomebody
    {
        /// <summary>He lies there, hurt or dead.</summary>
        bool Lies { get; }

        /// <param name="going">The vehicle's speed.</param>
        /// <param name="straight">How much of it goes straight at him, in metres a second.</param>
        /// <param name="highest">How far up him it reaches.</param>
        void RunInto(Vector3 going, float straight, BodyPart highest);
    }
}
