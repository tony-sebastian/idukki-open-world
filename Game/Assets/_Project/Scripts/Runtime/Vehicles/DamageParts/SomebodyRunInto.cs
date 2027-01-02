using System.Linq;
using Idukki.People;
using Idukki.Player;
using Idukki.Rules.People;
using Idukki.World;
using UnityEngine;

namespace Idukki.Vehicles
{
    /// <summary>
    /// A vehicle has run into somebody. People are not walls: what happens to them is theirs to say, by how straight and how high up it meets them, and the
    /// vehicle takes no harm.
    /// </summary>
    static class SomebodyRunInto
    {
        const float SpeedLeft = 0.88f;

        /// <param name="going">Its speed before it met him.</param>
        public static void By(VehicleController vehicle, Rigidbody body, Vector3 going, Person person, Collision hit)
        {
            bool was = person.Dead || person.Down;
            person.RunInto(going, StraightAt(going, hit), Strike.AtHeight(Highest(hit)));
            if (!person.Dead && !person.Down)
            {
                return;
            }

            body.linearVelocity = going * SpeedLeft;
            PlayerSession player = PlayerSession.Instance;
            if (!was && player && player.Vehicle == vehicle && Law.Instance)
            {
                Law.Instance.RunOver(person);
            }
        }

        /// <summary>The player himself, on foot.</summary>
        public static void By(Rigidbody body, Vector3 going, PlayerWalker he, Collision hit)
        {
            // He may be moving himself: what has just leapt off it goes beside it as fast as it does.
            if (he.IsRunInto(going, StraightAt(going - he.Velocity, hit)))
            {
                body.linearVelocity = going * SpeedLeft;
            }
        }

        // How much of its speed goes straight at what it met: along the side of the vehicle that is next to nothing.
        static float StraightAt(Vector3 going, Collision hit)
        {
            Vector3 into = hit.GetContact(0).normal;
            into.y = 0f;
            return Mathf.Abs(Vector3.Dot(going, into.normalized));
        }

        // How far up him it reaches, as a share of his height.
        static float Highest(Collision hit)
        {
            Bounds he = hit.collider.bounds;
            float top = Enumerable.Range(0, hit.contactCount).Max(i => hit.GetContact(i).point.y);
            return Mathf.InverseLerp(he.min.y, he.max.y, top);
        }
    }
}
