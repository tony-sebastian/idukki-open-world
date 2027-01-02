using OpenWorld.Rules.People;
using UnityEngine;

namespace OpenWorld.People
{
    /// <summary>His ways: up and down his stretch of the road (the rule: Beat), to a place he has to be at, away from something terrible, or away for
    /// good.</summary>
    sealed class PersonWays
    {
        const float RunsAt = 3.5f;
        const float ErrandPace = 1.5f;
        const float Arrived = 0.35f;

        readonly Transform _him;
        readonly PersonLegs _legs;
        readonly Beat _beat;
        readonly float _speed;
        Vector3 _start;
        Vector3? _errand;
        bool _leaves;
        float _gone;

        public PersonWays(Transform him, PersonLegs legs, int voice, float speed)
        {
            _him = him;
            _legs = legs;
            _speed = speed;
            _beat = new Beat(voice);
            _start = him.position;
        }

        public bool HasAnErrand => _errand != null;

        /// <summary>His stretch of the road begins where he stands now.</summary>
        public void BeginHere()
        {
            _start = _him.position;
            _beat.Restart();
        }

        public void StandStill(float seconds) => _beat.StandStill(seconds);

        /// <summary>To a place; with none, back to his beat, from here.</summary>
        public void GoTo(Vector3? place)
        {
            _errand = place;
            if (place == null)
            {
                BeginHere();
            }
        }

        public void Forget() => _errand = null;

        /// <summary>Stands at a place and goes off towards another, for good.</summary>
        public void Leave(Vector3 at, Vector3 towards)
        {
            Vector3 way = Level(towards - at);
            _him.SetPositionAndRotation(_legs.OnTheGround(at), Quaternion.LookRotation(way.sqrMagnitude > 0.01f ? way : Vector3.forward));
            _leaves = true;
            _errand = towards;
        }

        /// <summary>For how long he has been leaving, in seconds.</summary>
        public float GoneFor(float dt)
        {
            if (_leaves)
            {
                _gone += dt;
            }

            return _gone;
        }

        // Each returns how fast he goes by it.

        public float Beat(Vector3 end, float pace, float dt)
        {
            Vector3 to = Level((_beat.Outbound ? end : _start) - _him.position);
            return _beat.Walks(to.magnitude, dt) ? _legs.Towards(to, pace * _speed, dt) : 0f;
        }

        public float Errand(float dt)
        {
            Vector3 to = Level(_errand.Value - _him.position);
            if (to.magnitude > Arrived)
            {
                return _legs.Towards(to, ErrandPace * _speed, dt);
            }

            if (_leaves)
            {
                _errand = null;
            }

            return 0f;
        }

        public float RunFrom(Vector3 from, float dt)
        {
            Vector3 way = Level(_him.position - from);
            return _legs.Go(way.sqrMagnitude < 0.01f ? _him.forward : way, RunsAt, dt);
        }

        static Vector3 Level(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
