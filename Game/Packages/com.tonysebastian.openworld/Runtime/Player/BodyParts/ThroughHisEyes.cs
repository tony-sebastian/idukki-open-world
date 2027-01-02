using OpenWorld.Cameras;
using UnityEngine;

namespace OpenWorld.Player
{
    /// <summary>Whether he is seen from outside or through his own eyes, what of his head is left out then, and where he looks at the wheel.</summary>
    public sealed class ThroughHisEyes
    {
        const float NeckTurns = 68f;
        const float LooksRoundTo = 100f;

        readonly HeadOutOfSight _head;
        readonly FollowCamera _vehicle;
        readonly OnFootCamera _foot;

        public ThroughHisEyes(Animator body, FollowCamera vehicle, OnFootCamera foot)
        {
            _head = new HeadOutOfSight(body);
            _vehicle = vehicle;
            _foot = foot;
        }

        /// <summary>Through his own eyes, on foot.</summary>
        public bool OnFoot { get; private set; }

        /// <summary>His head is taken away, the view being from inside it.</summary>
        public bool Headless { get; private set; }

        /// <summary>On foot, by a camera behind him.</summary>
        public bool FromOutside => _foot && _foot.enabled && _foot.ThirdPerson;

        /// <summary>
        /// How far his head turns at the wheel, in degrees: to where the player looks, as far as a neck goes. Looked at from in front he minds the road: none.
        /// </summary>
        public float? Turned
        {
            get
            {
                if (!_vehicle || !_vehicle.enabled)
                {
                    return null;
                }

                float yaw = _vehicle.LookYaw;
                return Mathf.Abs(yaw) < LooksRoundTo ? Mathf.Clamp(yaw, -NeckTurns, NeckTurns) : null;
            }
        }

        public void Step(bool drives)
        {
            bool drivers = drives && _vehicle && _vehicle.enabled && _vehicle.CurrentView == FollowCamera.View.Driver;
            OnFoot = !drives && _foot && _foot.enabled && !_foot.ThirdPerson;
            Headless = drivers || OnFoot;
            bool noRoom = FromOutside && _foot.AtHisNeck;
            _head.Show(Headless || noRoom, OnFoot || noRoom);
        }
    }
}
