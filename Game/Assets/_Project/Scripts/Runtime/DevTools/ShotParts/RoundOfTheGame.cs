using Idukki.Cameras;
using Idukki.Player;
using Object = UnityEngine.Object;

namespace Idukki.DevTools
{
    /// <summary>Who goes round, and the camera that goes with a vehicle. A scene may have neither.</summary>
    sealed class RoundOfTheGame
    {
        public readonly PlayerSession He = PlayerSession.Instance;
        public readonly FollowCamera Road = Object.FindAnyObjectByType<FollowCamera>();

        public bool Drives => He && He.Vehicle && Road;
    }
}
