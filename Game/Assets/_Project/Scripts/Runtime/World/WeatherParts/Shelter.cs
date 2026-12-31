using Idukki.Player;
using UnityEngine;

namespace Idukki.World
{
    /// <summary>
    /// The roof over the one who looks: of the vehicle he sits in, or whatever stands above the eye that is not a tree. No rain falls inside the box it gives.
    /// </summary>
    sealed class Shelter
    {
        const float LooksEvery = 0.2f;
        const float Up = 25f;
        const float WidestRoof = 60f;

        static readonly Vector3 CabinMiddle = new Vector3(0f, 0.45f, -0.35f);
        static readonly Vector3 CabinHalf = new Vector3(0.80f, 0.95f, 1.35f);
        static readonly Vector3 UnderAWideRoof = new Vector3(8f, 0f, 8f);
        static readonly RaycastHit[] Above = new RaycastHit[12];

        Transform _vehicle;
        float _next;

        public bool There { get; private set; }

        /// <summary>From the world into the box.</summary>
        public Matrix4x4 Frame { get; private set; } = Matrix4x4.identity;

        /// <summary>Half the box's size; nothing when there is no roof.</summary>
        public Vector3 Half { get; private set; }

        public void Step(Vector3 eye, float dt)
        {
            _next -= dt;
            if (_next > 0f)
            {
                return;
            }

            _next = LooksEvery;
            PlayerSession player = PlayerSession.Instance;
            Transform vehicle = player && player.Vehicle ? player.Vehicle.transform : null;
            _vehicle = vehicle && (vehicle.position - eye).sqrMagnitude < 4f ? vehicle : null;
            There = _vehicle || Roof(eye);
            Half =
                _vehicle ? CabinHalf
                : There ? Half
                : Vector3.zero;
            Follow();
        }

        /// <summary>In a vehicle the box must follow it in every picture, not five times a second.</summary>
        public void Follow()
        {
            if (_vehicle)
            {
                Frame = Matrix4x4.TRS(_vehicle.TransformPoint(CabinMiddle), _vehicle.rotation, Vector3.one).inverse;
            }
        }

        bool Roof(Vector3 eye)
        {
            int n = Physics.RaycastNonAlloc(eye, Vector3.up, Above, Up, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider over = Above[i].collider;
                if (over is TerrainCollider or CapsuleCollider || over.GetComponentInParent<Rigidbody>())
                {
                    continue;
                }

                Bounds box = over.bounds;
                bool wide = Mathf.Max(box.size.x, box.size.z) > WidestRoof;
                if (wide)
                {
                    box = new Bounds(new Vector3(eye.x, box.center.y, eye.z), UnderAWideRoof + Vector3.up * box.size.y);
                }

                Frame = Matrix4x4.Translate(-box.center);
                Half = box.extents;
                return true;
            }

            return false;
        }
    }
}
