using OpenWorld.Rules.People;
using UnityEngine;

namespace Idukki.Life
{
    /// <summary>Whether the police can see somebody: near enough, and with nothing between but people and vehicles.</summary>
    static class Sight
    {
        public static bool Clear(Vector3 eye, Vector3 head)
        {
            Vector3 to = head - eye;
            if (to.magnitude > Pursuit.Sees)
            {
                return false;
            }

            bool something = Physics.Raycast(
                eye,
                to.normalized,
                out RaycastHit hit,
                to.magnitude - 0.6f,
                ~0,
                QueryTriggerInteraction.Ignore
            );
            return !something || hit.collider is CharacterController || hit.collider.attachedRigidbody;
        }
    }
}
