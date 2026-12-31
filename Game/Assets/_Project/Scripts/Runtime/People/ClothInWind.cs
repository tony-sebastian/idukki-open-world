using Idukki.World;
using UnityEngine;

namespace Idukki.People
{
    /// <summary>
    /// What makes a person's clothes cloth in the game: the parts that hang free (the tail of a shirt, the ends of its sleeves, the
    /// mundu below the seat) are moved by Unity's Cloth, pushed by the wind that blows where he stands and by his own movement.
    /// Where the cloth is held (waist, collar, shoulders) it does not move at all: Editor/World/ClothFactory says how far each point may go.
    /// </summary>
    public sealed class ClothInWind : MonoBehaviour
    {
        const float Push = 11f;
        const float Flutter = 5f; // metres a second squared for a wind of 1: enough to lift a shirt tail, not to tear it off

        [SerializeField]
        Cloth[] _cloth = System.Array.Empty<Cloth>();
        Vector3 _was;
        bool _started;

        public Cloth[] Cloth => _cloth;

        public void Configure(Cloth[] cloth) => _cloth = cloth;

        void LateUpdate()
        {
            Vector3 here = transform.position;
            bool jumped = _started && (here - _was).sqrMagnitude > 4f;
            _was = here;
            _started = true; // put somewhere else: the cloth must not be dragged across the map
            bool sheltered = Weather.Instance && Weather.Instance.Sheltered;
            Vector3 wind = sheltered ? Vector3.zero : WindField.At(here);
            var push = new Vector3(wind.x, 0f, wind.z) * Push;
            Vector3 flutter = Vector3.one * (wind.y * Flutter);
            foreach (Cloth cloth in _cloth)
            {
                if (!cloth || !cloth.enabled || !cloth.gameObject.activeInHierarchy)
                {
                    continue;
                }

                if (jumped)
                {
                    cloth.ClearTransformMotion();
                }

                cloth.externalAcceleration = push;
                cloth.randomAcceleration = flutter;
            }
        }
    }
}
