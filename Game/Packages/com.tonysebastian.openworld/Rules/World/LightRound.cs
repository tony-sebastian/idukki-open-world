using System.Collections.Generic;

namespace OpenWorld.Rules.World
{
    /// <summary>
    /// The few real lights that go round with the player, and the lamps they stand at. A light that is wanted elsewhere goes out first
    /// and comes up there; a lamp that already has one keeps it. <typeparamref name="T"/> is whatever a lamp is to the game.
    /// </summary>
    public sealed class LightRound<T>
        where T : class
    {
        readonly List<Place> _places = new List<Place>();
        readonly List<(float Far, T Lamp)> _near = new List<(float Far, T Lamp)>();
        readonly HashSet<T> _wanted = new HashSet<T>();

        /// <summary>The lights that have been made, each where it stands now.</summary>
        public IReadOnlyList<Place> Places => _places;

        /// <summary>A lamp is <paramref name="far"/> metres off. Said of every lamp before <see cref="Share"/>.</summary>
        public void Tell(T lamp, float far)
        {
            if (far < EveningLamps.Reach)
            {
                _near.Add((far, lamp));
            }
        }

        /// <summary>The nearest of those that were told have the lights from now on, <paramref name="most"/> at the most.</summary>
        public void Share(int most)
        {
            _near.Sort((a, b) => a.Far.CompareTo(b.Far));
            _wanted.Clear();
            for (int i = 0; i < _near.Count && i < most; i++)
            {
                _wanted.Add(_near[i].Lamp);
            }

            _near.Clear();
            foreach (T lamp in _wanted)
            {
                if (_places.Exists(place => place.Lamp == lamp))
                {
                    continue;
                }

                Place free = _places.Find(place => place.Lamp == null) ?? OneMore();
                free?.StandAt(lamp);
            }
        }

        /// <summary>The lights come up and go down.</summary>
        public void Step(float seconds)
        {
            foreach (Place place in _places)
            {
                place.Step(place.Lamp != null && _wanted.Contains(place.Lamp), seconds);
            }
        }

        Place OneMore()
        {
            if (_places.Count >= EveningLamps.MostMade)
            {
                return null;
            }

            var made = new Place();
            _places.Add(made);
            return made;
        }

        /// <summary>One of the lights: the lamp it stands at, or none, and how far it has come up.</summary>
        public sealed class Place
        {
            public T Lamp { get; private set; }

            public float Up { get; private set; }

            /// <summary>How often it has been given a new lamp: when this changes, the light is to be moved.</summary>
            public int Moves { get; private set; }

            internal void StandAt(T lamp)
            {
                Lamp = lamp;
                Up = 0f;
                Moves++;
            }

            internal void Step(bool stays, float seconds)
            {
                Up = EveningLamps.Up(Up, stays, seconds);
                if (!stays && Up <= 0f)
                {
                    Lamp = null;
                }
            }
        }
    }
}
