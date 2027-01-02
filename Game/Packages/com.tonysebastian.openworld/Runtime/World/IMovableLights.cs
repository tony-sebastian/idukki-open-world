using System.Collections.Generic;
using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>Lamps that go about, a vehicle's: they shine on leaves and grass like those that stand.</summary>
    public interface IMovableLights
    {
        bool Shines { get; }

        /// <summary>Adds its lights to a list, without making garbage: it is asked at every picture.</summary>
        void Tell(List<Light> shining);
    }
}
