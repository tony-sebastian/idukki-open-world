using OpenWorld.Rules.People;
using OpenWorld.Vehicles;
using UnityEngine;

namespace OpenWorld.People
{
    /// <summary>He looks out for vehicles, and jumps aside for one, to the side he is already on. A child is let through before it is near.</summary>
    sealed class PersonLookOut
    {
        const float SameLevel = 3f;
        const float EachStepAtMost = 0.6f;
        const float BeforeItsMiddle = 0.3f;

        readonly Transform _he;
        readonly PersonBody _body;
        readonly PersonLegs _legs;
        Vector3 _way;
        float _for;
        float _next;

        public PersonLookOut(Transform he, PersonBody body, PersonLegs legs)
        {
            _he = he;
            _body = body;
            _legs = legs;
        }

        public bool Jumping => _for > 0f;

        public void Look(bool child, float dt)
        {
            _next -= dt;
            if (_next > 0f)
            {
                return;
            }

            _next = OutOfTheWay.LooksEvery;
            bool close = false;
            foreach (VehicleController v in VehicleController.All)
            {
                if (!v)
                {
                    continue;
                }

                Vector3 to = _he.position - v.transform.position;
                if (Mathf.Abs(to.y) > SameLevel)
                {
                    continue;
                }

                to.y = 0f;
                close |= to.magnitude < OutOfTheWay.CloseTo;
                if (to.magnitude < OutOfTheWay.LooksWithin && JumpsFor(v, to, child))
                {
                    break;
                }
            }

            if (child)
            {
                _body.LetsThrough(close);
            }
        }

        /// <summary>He is hooted at: a few steps to the side he is on, or from before its middle to the edge that vehicles keep to, the left.</summary>
        public void MakeRoom(Vector3 from, Vector3 way)
        {
            if (Jumping)
            {
                return;
            }

            way.y = 0f;
            way.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, way);
            float aside = Vector3.Dot(_he.position - from, right);
            Jump(aside > BeforeItsMiddle ? right : -right);
        }

        public void Jump(Vector3 way)
        {
            way.y = 0f;
            _way = way.normalized;
            _for = OutOfTheWay.Lasts;
        }

        /// <returns>How fast he goes.</returns>
        public float Step(bool child, float dt)
        {
            _for -= dt;
            float quick = OutOfTheWay.Quick(child);
            _legs.Step(_way * (quick * dt), EachStepAtMost);
            _legs.Face(_way, dt * 3f);
            return quick;
        }

        bool JumpsFor(VehicleController v, Vector3 to, bool child)
        {
            Vector3 going = v.Velocity;
            going.y = 0f;
            float speed = going.magnitude;
            going.Normalize();
            float ahead = Vector3.Dot(to, going);
            Vector3 aside = to - going * ahead;
            if (!OutOfTheWay.Jumps(child, ahead, aside.magnitude, speed))
            {
                return false;
            }

            Jump(aside.sqrMagnitude > 0.02f ? aside : Vector3.Cross(Vector3.up, going));
            return true;
        }
    }
}
