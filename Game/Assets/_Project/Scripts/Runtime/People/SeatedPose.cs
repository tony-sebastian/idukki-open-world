using Idukki.Vehicles;
using UnityEngine;

namespace Idukki.People
{
    /// <summary>
    /// How anybody sits at the controls of any vehicle: hands on the wheel or the bars, feet on the floor and the pedals and never through them,
    /// eyes on the road. Call <see cref="Apply"/> from OnAnimatorIK while seated and <see cref="Release"/> when not.
    /// </summary>
    public sealed class SeatedPose
    {
        float _pedal, _glance;

        public void Apply(Animator animator, Transform body, VehicleController vehicle, VehicleCabin cabin)
        {
            Transform car = vehicle.transform; float dt = Time.deltaTime; SteeringWheel steering = cabin.Steering;
            _pedal = Mathf.MoveTowards(_pedal, vehicle.Throttle01, dt * 5f); _glance = Mathf.Lerp(_glance, vehicle.SteerAngle, 1f - Mathf.Exp(-5f * dt));
            for (int side = 0; side < 2; side++)
            {
                // The right foot goes down with the accelerator.
                bool left = side == 0; AvatarIKGoal foot = left ? AvatarIKGoal.LeftFoot : AvatarIKGoal.RightFoot, hand = left ? AvatarIKGoal.LeftHand : AvatarIKGoal.RightHand;
                AvatarIKHint knee = left ? AvatarIKHint.LeftKnee : AvatarIKHint.RightKnee, elbow = left ? AvatarIKHint.LeftElbow : AvatarIKHint.RightElbow; Vector3 ankle = cabin.Foot(left, out float toes); if (!left) toes -= 14f * _pedal;
                animator.SetIKPositionWeight(foot, 1f); animator.SetIKPosition(foot, car.TransformPoint(ankle)); animator.SetIKRotationWeight(foot, 1f); animator.SetIKRotation(foot, car.rotation * Quaternion.Euler(-toes, left ? -8f : 8f, 0f));
                animator.SetIKHintPositionWeight(knee, 0.9f); animator.SetIKHintPosition(knee, car.TransformPoint(new Vector3(Mathf.Lerp(cabin.BodySeat.x, ankle.x, 1.25f), ankle.y + 0.7f, ankle.z + 0.15f)));
                if (!steering) continue;
                // Elbows out and down, as they hang when holding a wheel, not tucked into the ribs.
                animator.SetIKPositionWeight(hand, 1f); animator.SetIKPosition(hand, steering.GripWorld(left)); animator.SetIKHintPositionWeight(elbow, 0.6f); animator.SetIKHintPosition(elbow, body.TransformPoint(new Vector3(left ? -0.42f : 0.42f, 0.72f, -0.03f)));
            }
            animator.SetLookAtWeight(1f, 0f, 0.85f, 0f, 0.55f); animator.SetLookAtPosition(car.TransformPoint(cabin.DriverEye + Quaternion.Euler(3f, _glance * 0.8f, 0f) * Vector3.forward * 20f));
        }

        public static void Release(Animator animator)
        {
            animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f); animator.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f); animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, 0f); animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, 0f); animator.SetLookAtWeight(0f);
        }
    }
}
