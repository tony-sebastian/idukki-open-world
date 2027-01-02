using System;
using System.Collections;
using OpenWorld.Rules.Vehicles;
using UnityEngine;

namespace OpenWorld.Vehicles
{
    /// <summary>
    /// Puts a vehicle that lies on its side or its roof back on its wheels: it turns about its length with its lowest edge on the ground, slowly at first,
    /// then over the top and down onto its wheels (the rule: SettingUpright). Whoever pushes stands on the roof side.
    /// </summary>
    public static class VehicleRighting
    {
        const float StandsOff = 0.62f;

        /// <summary>How far over a vehicle has to lie, and be at rest, before it can be pushed.</summary>
        public static bool Overturned(VehicleController v) => v && SettingUpright.Overturned(v.transform.up.y, v.SpeedKmh);

        /// <summary>The side to push from: the way the roof points, level; for one on its roof, its right.</summary>
        public static Vector3 PushFrom(VehicleController v)
        {
            Vector3 roof = Level(v.transform.up);
            return (roof.magnitude < 0.35f ? Level(v.transform.right) : roof).normalized;
        }

        /// <summary>The box round all of a vehicle's solid parts, as it lies.</summary>
        public static Bounds Box(VehicleController v)
        {
            var box = new Bounds(v.transform.position, Vector3.zero);
            foreach (Collider c in v.GetComponentsInChildren<Collider>())
            {
                if (c is not WheelCollider && !c.isTrigger)
                {
                    box.Encapsulate(c.bounds);
                }
            }

            return box;
        }

        /// <summary>Where the pusher's feet go, as the vehicle lies now.</summary>
        public static Vector3 Stand(VehicleController v, Vector3 from)
        {
            Bounds box = Box(v);
            float reach = Mathf.Abs(from.x) * box.extents.x + Mathf.Abs(from.z) * box.extents.z;
            Vector3 at = new Vector3(box.center.x, box.max.y + 1f, box.center.z) + from * (reach + StandsOff);
            foreach (RaycastHit hit in Physics.RaycastAll(at, Vector3.down, box.size.y + 6f, ~0, QueryTriggerInteraction.Ignore))
            {
                bool ground = !hit.collider.attachedRigidbody && hit.collider is not CharacterController;
                if (ground)
                {
                    return new Vector3(at.x, hit.point.y, at.z);
                }
            }

            return new Vector3(at.x, box.min.y, at.z);
        }

        public static IEnumerator Right(VehicleController v, float seconds, Action<Vector3, Vector3> pusher)
        {
            Transform t = v.transform;
            Vector3 from = PushFrom(v);
            Vector3 at = t.position;
            Quaternion start = t.rotation;
            Quaternion upright = Upright(t, from);
            float turn = SettingUpright.Turn(Vector3.SignedAngle(t.up, Vector3.up, t.forward), Vector3.Dot(t.right, from) > 0f);
            float ground = Box(v).min.y;
            var body = v.GetComponent<Rigidbody>();
            body.isKinematic = true;
            for (float s = 0f; s < seconds; s += Time.deltaTime)
            {
                float done = SettingUpright.Done(s / seconds);
                Quaternion rolled = Quaternion.AngleAxis(turn * done, start * Vector3.forward) * start;
                t.SetPositionAndRotation(at - from * (0.55f * done), Quaternion.Slerp(rolled, upright, done * done));
                KeepOnTheGround(v, ground);
                if (s / seconds < SettingUpright.LetsGoAt)
                {
                    pusher?.Invoke(Stand(v, from), -from);
                }

                yield return null;
            }

            body.isKinematic = false;
            v.Teleport(t.position + Vector3.up * 0.35f, upright);
        }

        static Vector3 Level(Vector3 way) => new Vector3(way.x, 0f, way.z);

        static Quaternion Upright(Transform t, Vector3 from)
        {
            Vector3 ahead = Level(t.forward);
            if (ahead.sqrMagnitude < 0.01f)
            {
                ahead = Vector3.Cross(Vector3.up, from);
            }

            return Quaternion.LookRotation(ahead.normalized, Vector3.up);
        }

        static void KeepOnTheGround(VehicleController v, float ground)
        {
            Physics.SyncTransforms();
            v.transform.position += Vector3.up * (ground + 0.02f - Box(v).min.y);
            Physics.SyncTransforms();
        }
    }
}
