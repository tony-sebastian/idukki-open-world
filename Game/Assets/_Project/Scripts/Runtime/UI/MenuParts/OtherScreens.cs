using UnityEngine;

namespace Idukki.UI
{
    /// <summary>The screens beside the pause menu that close with the same key: the large map and the clothes shop.</summary>
    static class OtherScreens
    {
        /// <summary>One of them is open, or closed in this very picture: the key is theirs.</summary>
        public static bool HaveTheKeys => OpenWorld.Core.GameState.Starting || MapHas || ShopHas;

        static bool MapHas => (WorldMap.Instance && WorldMap.Instance.Open) || Time.frameCount == WorldMap.ClosedOnFrame;

        static bool ShopHas => (DressShop.Instance && DressShop.Instance.Open) || Time.frameCount == DressShop.ClosedOnFrame;
    }
}
