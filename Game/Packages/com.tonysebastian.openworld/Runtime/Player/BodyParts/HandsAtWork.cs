using OpenWorld.People;
using OpenWorld.Vehicles;
using UnityEngine;

namespace OpenWorld.Player
{
    /// <summary>His fingers: closed round the wheel or the grips once his hands are there, or into fists for what he strikes with.</summary>
    public sealed class HandsAtWork
    {
        const float ClosesPerSecond = 4f;

        readonly HandGrip _left;
        readonly HandGrip _right;

        public HandsAtWork(Animator body)
        {
            _left = new HandGrip(body, false);
            _right = new HandGrip(body, true);
        }

        /// <summary>How closed they are round a wheel: 0 (open, as animated) to 1.</summary>
        public float Holding { get; private set; }

        /// <param name="cabin">Of the vehicle he sits in; none on foot.</param>
        /// <param name="there">His hands have reached the wheel.</param>
        public void Step(VehicleCabin cabin, bool there, float dt)
        {
            bool wheel = cabin && cabin.Steering && there;
            Holding = Mathf.MoveTowards(Holding, wheel ? 1f : 0f, dt * ClosesPerSecond);
            if (Holding > 0.01f)
            {
                SeatedPose.Hold(_left, _right, cabin, Holding);
                return;
            }

            if (InHisHands.FistRight)
            {
                _right.Close(1f);
            }

            if (InHisHands.FistLeft)
            {
                _left.Close(1f);
            }
        }
    }
}
