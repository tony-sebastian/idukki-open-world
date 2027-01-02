using OpenWorld.Vehicles;
using UnityEngine;

namespace OpenWorld.People
{
    /// <summary>
    /// How anybody sits at the controls of any vehicle: hands on the wheel or the bars, feet on the floor and the pedals and never through them,
    /// eyes on the road. Call <see cref="Apply"/> from OnAnimatorIK while seated and <see cref="Release"/> when not.
    /// </summary>
    public sealed class SeatedPose
    {
        const float RimThick = 0.015f;
        const float BarThick = 0.018f;

        float _pedal;
        float _glance;

        /// <summary>After the animation has run: the hands lie along the rim and close round it.</summary>
        public static void Hold(HandGrip left, HandGrip right, VehicleCabin cabin, float amount)
        {
            SteeringWheel steering = cabin ? cabin.Steering : null;
            if (!steering)
            {
                return;
            }

            for (int side = 0; side < 2; side++)
            {
                steering.GripLie(side == 0, out Vector3 fingers, out Vector3 thumb);
                HandGrip hand = side == 0 ? left : right;
                hand.Turn(fingers, thumb, amount, steering.GripsTurn ? 75f : 14f);
                hand.HoldOnTo(steering.GripsTurn ? BarThick : RimThick, amount);
                hand.BringTo(steering.Held(side == 0), amount);
            }
        }

        /// <param name="look">Where he looks, in degrees to the right of straight ahead, or null for into the bend.</param>
        /// <param name="was">Where the vehicle was when his body was last put into it. A body that is not fastened to it is a picture behind while his limbs
        /// are worked out; aimed at where the grips are by now his hands ran ahead of him, the more the faster he drove (P-0126). Null: fastened to it.</param>
        public void Apply(
            Animator animator,
            Transform body,
            VehicleController vehicle,
            VehicleCabin cabin,
            float? look = null,
            Pose? was = null
        )
        {
            Transform car = vehicle.transform;
            Pose then = was ?? new Pose(car.position, car.rotation);
            Vector3 At(Vector3 inTheCar) => then.position + then.rotation * inTheCar;
            float dt = Time.deltaTime;
            SteeringWheel steering = cabin.Steering;
            animator.bodyRotation = Quaternion.AngleAxis(cabin.Bowed, then.right) * animator.bodyRotation;
            _pedal = Mathf.MoveTowards(_pedal, vehicle.Throttle01, dt * 5f);
            _glance = Mathf.Lerp(_glance, look ?? vehicle.SteerAngle * 0.8f, 1f - Mathf.Exp(-5f * dt));
            for (int side = 0; side < 2; side++)
            {
                // The right foot goes down with the accelerator.
                bool left = side == 0;
                AvatarIKGoal foot = left ? AvatarIKGoal.LeftFoot : AvatarIKGoal.RightFoot;
                AvatarIKGoal hand = left ? AvatarIKGoal.LeftHand : AvatarIKGoal.RightHand;
                AvatarIKHint knee = left ? AvatarIKHint.LeftKnee : AvatarIKHint.RightKnee;
                AvatarIKHint elbow = left ? AvatarIKHint.LeftElbow : AvatarIKHint.RightElbow;
                Vector3 ankle = cabin.Foot(left, out float toes);
                if (!left)
                {
                    toes -= 14f * _pedal;
                }

                animator.SetIKPositionWeight(foot, 1f);
                animator.SetIKPosition(foot, At(ankle));
                animator.SetIKRotationWeight(foot, 1f);
                animator.SetIKRotation(foot, then.rotation * Quaternion.Euler(-toes, left ? -8f : 8f, 0f));
                animator.SetIKHintPositionWeight(knee, 0.9f);
                animator.SetIKHintPosition(
                    knee,
                    At(new Vector3(Mathf.Lerp(cabin.BodySeat.x, ankle.x, 1.25f), ankle.y + 0.7f, ankle.z + 0.15f))
                );
                if (!steering)
                {
                    continue;
                }
                // Elbows out and down, as they hang when holding a wheel, not tucked into the ribs.
                animator.SetIKPositionWeight(hand, 1f);
                animator.SetIKPosition(hand, At(car.InverseTransformPoint(steering.GripWorld(left))));
                animator.SetIKHintPositionWeight(elbow, 0.6f);
                animator.SetIKHintPosition(elbow, body.TransformPoint(new Vector3(left ? -0.42f : 0.42f, 0.72f, -0.03f)));
            }
            animator.SetLookAtWeight(1f, 0.12f, 0.9f, 0f, 0.35f);
            animator.SetLookAtPosition(At(cabin.DriverEye + Quaternion.Euler(3f, _glance, 0f) * Vector3.forward * 20f));
        }

        public static void Release(Animator animator)
        {
            animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
            animator.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f);
            animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, 0f);
            animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, 0f);
            animator.SetIKHintPositionWeight(AvatarIKHint.LeftKnee, 0f);
            animator.SetIKHintPositionWeight(AvatarIKHint.RightKnee, 0f);
            animator.SetLookAtWeight(0f);
        }
    }
}
