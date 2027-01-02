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

        // Cloth is worked out only while its garment is seen: unseen it stood still, and his shirt hung behind him in the first pictures (P-0125). Asked
        // for so, it goes on. It is never switched off and on again: on the owner's phone the garment did not come back onto the picture at all (P-0134).
        void Awake()
        {
            foreach (Cloth cloth in _cloth)
            {
                if (cloth && cloth.TryGetComponent(out SkinnedMeshRenderer garment))
                {
                    garment.updateWhenOffscreen = true;
                }
            }
        }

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
            for (int i = 0; i < _cloth.Length; i++)
            {
                Cloth cloth = _cloth[i];
                if (!cloth || !cloth.gameObject.activeInHierarchy)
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
