using System.Collections;
using UnityEngine;

namespace Idukki.Vehicles
{
    /// <summary>
    /// Puts a vehicle that lies on its side or its roof back on its wheels, rolling it over as people do: it turns about its length with its
    /// lowest edge on the ground, slowly at first, then over the top and down onto its wheels. Whoever pushes stands on the roof side.
    /// </summary>
    public static class VehicleRighting
    {
        /// <summary>How far over a vehicle has to lie, and be at rest, before it can be pushed: more than 60 degrees from upright.</summary>
        public static bool Overturned(VehicleController v) => v && v.transform.up.y < 0.5f && v.SpeedKmh < 4f;

        /// <summary>The side to push from: the way the roof points, level; for one on its roof, its right.</summary>
        public static Vector3 PushFrom(VehicleController v)
        {
            Vector3 roof = v.transform.up; roof.y = 0f; if (roof.magnitude < 0.35f) { roof = v.transform.right; roof.y = 0f; }
            return roof.normalized;
        }

        /// <summary>The box round all of a vehicle's solid parts, as it lies.</summary>
        public static Bounds Box(VehicleController v)
        {
            var box = new Bounds(v.transform.position, Vector3.zero); foreach (Collider c in v.GetComponentsInChildren<Collider>()) if (c is not WheelCollider && !c.isTrigger) box.Encapsulate(c.bounds); return box;
        }

        /// <summary>Where the pusher's feet go when the vehicle is <paramref name="done"/> of the way over.</summary>
        public static Vector3 Stand(VehicleController v, Vector3 from)
        {
            Bounds box = Box(v); float reach = Mathf.Abs(from.x) * box.extents.x + Mathf.Abs(from.z) * box.extents.z; Vector3 at = new Vector3(box.center.x, box.max.y + 1f, box.center.z) + from * (reach + 0.62f);
            foreach (RaycastHit hit in Physics.RaycastAll(at, Vector3.down, box.size.y + 6f, ~0, QueryTriggerInteraction.Ignore)) if (!hit.collider.attachedRigidbody && !(hit.collider is CharacterController)) { at.y = hit.point.y; return at; }
            at.y = box.min.y; return at;
        }

        public static IEnumerator Right(VehicleController v, float seconds, System.Action<Vector3, Vector3> pusher)
        {
            var body = v.GetComponent<Rigidbody>(); Vector3 from = PushFrom(v), along = Vector3.Cross(Vector3.up, from).normalized; Transform t = v.transform;
            Quaternion start = t.rotation; Vector3 ahead = t.forward; ahead.y = 0f; if (ahead.sqrMagnitude < 0.01f) ahead = along; Quaternion upright = Quaternion.LookRotation(ahead.normalized, Vector3.up);
            // The turn is made about the length of the vehicle, over the side away from the pusher, never end over end.
            float turn = Vector3.SignedAngle(t.up, Vector3.up, t.forward); if (Mathf.Abs(turn) > 150f) turn = Vector3.Dot(t.right, from) > 0f ? 180f : -180f;
            body.isKinematic = true; Vector3 at = t.position; float ground = Box(v).min.y;
            for (float s = 0f; s < seconds; s += Time.deltaTime)
            {
                float u = s / seconds, done = u * u * (3f - 2f * u); done = Mathf.Lerp(done * done, done, done);        // hard to get moving, easy once it is over the top
                Quaternion rolled = Quaternion.AngleAxis(turn * done, start * Vector3.forward) * start; t.rotation = Quaternion.Slerp(rolled, upright, done * done);
                t.position = at - from * (0.55f * done); Physics.SyncTransforms(); t.position += Vector3.up * (ground + 0.02f - Box(v).min.y); Physics.SyncTransforms();
                if (u < 0.8f) pusher?.Invoke(Stand(v, from), -from);
                yield return null;
            }
            body.isKinematic = false; v.Teleport(t.position + Vector3.up * 0.35f, upright);
        }
    }
}
