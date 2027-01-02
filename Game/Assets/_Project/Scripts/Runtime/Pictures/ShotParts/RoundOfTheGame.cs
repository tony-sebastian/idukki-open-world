using Idukki.Player;
using OpenWorld.Cameras;
using Object = UnityEngine.Object;

namespace Idukki.Pictures
{
    /// <summary>Who goes round, and the camera that goes with a vehicle. A scene may have neither.</summary>
    sealed class RoundOfTheGame
    {
        public PlayerSession He { get; } = PlayerSession.Instance;
        public FollowCamera Road { get; } = Object.FindAnyObjectByType<FollowCamera>();

        public bool Drives => He && He.Vehicle && Road;
    }
}
