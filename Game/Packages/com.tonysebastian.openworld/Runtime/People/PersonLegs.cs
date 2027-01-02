using System.Linq;
using UnityEngine;

namespace OpenWorld.People
{
    /// <summary>How somebody gets about on the ground: turns, steps, goes round what stands in his way; and his legs on a bench.</summary>
    sealed class PersonLegs
    {
        const float TurnsASecond = 220f;
        const float BenchHigher = 0.07f; // the clip was made on a low chair: on a bench the knees open until the feet reach the floor

        static readonly RaycastHit[] Hits = new RaycastHit[8];
        static readonly float[] Ways = { 0f, 35f, -35f, 75f, -75f, 115f, -115f };

        readonly Transform _him;
        readonly Collider _own;
        Transform[] _bones;

        public PersonLegs(Transform him, Collider own)
        {
            _him = him;
            _own = own;
        }

        /// <summary>He makes no more of them than this, in metres a second: a wounded leg.</summary>
        public float AtMost { get; set; } = float.MaxValue;

        /// <summary>The ground under a point: the highest thing below it that is not himself or a vehicle.</summary>
        public Vector3 OnTheGround(Vector3 at)
        {
            int n = Physics.RaycastNonAlloc(at + Vector3.up * 1.6f, Vector3.down, Hits, 6f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MinValue;
            for (int i = 0; i < n; i++)
            {
                if (Hits[i].collider != _own && !Hits[i].collider.attachedRigidbody)
                {
                    best = Mathf.Max(best, Hits[i].point.y);
                }
            }

            if (best > float.MinValue)
            {
                at.y = best;
            }

            return at;
        }

        public void Face(Vector3 direction, float dt)
        {
            if (direction.sqrMagnitude < 1e-4f)
            {
                return;
            }

            _him.rotation = Quaternion.RotateTowards(_him.rotation, Quaternion.LookRotation(direction, Vector3.up), TurnsASecond * dt);
        }

        /// <summary>A step by so much; not up or down more than <paramref name="atMost"/>.</summary>
        public void Step(Vector3 by, float atMost = float.MaxValue)
        {
            Vector3 next = OnTheGround(_him.position + by);
            if (Mathf.Abs(next.y - _him.position.y) < atMost)
            {
                _him.position = next;
            }
        }

        /// <summary>Walks towards a place, turning to it first; returns how fast he goes.</summary>
        public float Towards(Vector3 to, float speed, float dt)
        {
            Face(to, dt);
            speed = Mathf.Min(speed, AtMost) * Mathf.Clamp01(Vector3.Dot(_him.forward, to.normalized));
            Step(_him.forward * (speed * dt));
            return speed;
        }

        /// <summary>Goes a way at a speed, round what stands in it: the clearest of a few directions, nearest to the one wanted.</summary>
        /// <returns>How fast he goes.</returns>
        public float Go(Vector3 way, float speed, float dt)
        {
            speed = Mathf.Min(speed, AtMost);
            way.y = 0f;
            way.Normalize();
            foreach (float turn in Ways)
            {
                Vector3 d = Quaternion.Euler(0f, turn, 0f) * way;
                if (Blocked(d))
                {
                    continue;
                }

                Face(d, dt * 2f);
                break;
            }

            Step(_him.forward * (speed * dt), 0.5f);
            return speed;
        }

        /// <summary>On a bench: his feet down to the floor.</summary>
        public void ReachTheFloor(PersonBody he)
        {
            if (!he.Moves)
            {
                return;
            }

            Animator body = he.Animator;
            _bones ??= new[]
            {
                HumanBodyBones.LeftUpperLeg,
                HumanBodyBones.LeftLowerLeg,
                HumanBodyBones.LeftFoot,
                HumanBodyBones.RightUpperLeg,
                HumanBodyBones.RightLowerLeg,
                HumanBodyBones.RightFoot,
            }
                .Select(body.GetBoneTransform)
                .ToArray();
            if (_bones.Any(b => !b))
            {
                return;
            }

            float lower = BenchHigher * _him.localScale.y;
            Lower(_bones[0], _bones[1], _bones[2], lower);
            Lower(_bones[3], _bones[4], _bones[5], lower);
        }

        static void Lower(Transform hip, Transform knee, Transform foot, float by)
        {
            Quaternion sole = foot.rotation;
            Vector3 to = foot.position + Vector3.down * by;
            float a = Vector3.Distance(hip.position, knee.position);
            float b = Vector3.Distance(knee.position, foot.position);
            float d = Mathf.Clamp(Vector3.Distance(hip.position, to), 0.05f, a + b - 0.002f);
            Vector3 up = hip.position - knee.position;
            Vector3 down = foot.position - knee.position;
            Vector3 axis = Vector3.Cross(up, down);
            if (axis.sqrMagnitude < 1e-8f)
            {
                return;
            }

            float want = Mathf.Acos(Mathf.Clamp((a * a + b * b - d * d) / (2f * a * b), -1f, 1f)) * Mathf.Rad2Deg;
            knee.rotation = Quaternion.AngleAxis(want - Vector3.Angle(up, down), axis.normalized) * knee.rotation;
            hip.rotation = Quaternion.FromToRotation(foot.position - hip.position, to - hip.position) * hip.rotation;
            foot.rotation = sole;
        }

        bool Blocked(Vector3 way)
        {
            bool something = Physics.SphereCast(
                _him.position + Vector3.up * 0.9f,
                0.25f,
                way,
                out RaycastHit hit,
                1.6f,
                ~0,
                QueryTriggerInteraction.Ignore
            );
            return something && hit.collider != _own && hit.collider is not CharacterController;
        }
    }
}
