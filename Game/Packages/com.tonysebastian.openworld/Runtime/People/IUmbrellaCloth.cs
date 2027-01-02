using UnityEngine;

namespace OpenWorld.People
{
    /// <summary>Cloth, steel and handle of the umbrellas people carry.</summary>
    public interface IUmbrellaCloth
    {
        Material Steel { get; }
        Material Handle { get; }

        /// <param name="seed">Each has his own colour.</param>
        /// <param name="child">A child's are gayer.</param>
        Material Cloth(int seed, bool child);
    }
}
