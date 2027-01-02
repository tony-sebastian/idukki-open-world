using System.Collections.Generic;
using OpenWorld.People;
using UnityEngine;

namespace Idukki.Life
{
    /// <summary>
    /// The people who walk the roads. One taken off the road is kept and set on it again further on: making a person takes a moment that is seen as a hitch,
    /// on a phone above all. Whoever was hurt, frightened or in a fight is not kept.
    /// </summary>
    sealed class WalkersAtHand
    {
        const float SeenWithin = 150f;
        const float WalkClipSpeed = 1.39f;

        readonly GameObject[] _prefabs;
        readonly Transform _under;
        readonly Queue<Person> _kept = new Queue<Person>();
        int _made;

        public WalkersAtHand(GameObject[] prefabs, Transform under)
        {
            _prefabs = prefabs;
            _under = under;
        }

        public Person Take(Vector3 at, Quaternion facing)
        {
            if (!_kept.TryDequeue(out Person one))
            {
                one = Make(at, facing);
            }

            one.transform.SetPositionAndRotation(at, facing);
            one.gameObject.SetActive(true);
            return one;
        }

        public void Give(Person one, bool sound)
        {
            if (!sound)
            {
                Object.Destroy(one.gameObject);
                return;
            }

            one.gameObject.SetActive(false);
            _kept.Enqueue(one);
        }

        public void Clear()
        {
            while (_kept.TryDequeue(out Person one))
            {
                Object.Destroy(one.gameObject);
            }
        }

        Person Make(Vector3 at, Quaternion facing)
        {
            GameObject made = Object.Instantiate(_prefabs[_made % _prefabs.Length], at, facing, _under);
            made.name = "Passer-by, " + _prefabs[_made % _prefabs.Length].name; // an old one is known by it
            var one = made.GetComponent<Person>();
            one.Configure(Person.Role.Bystander, _made++, false, Vector3.zero, WalkClipSpeed);
            one.SetSeenWithin(SeenWithin);
            return one;
        }
    }
}
