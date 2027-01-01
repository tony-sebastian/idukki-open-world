using UnityEngine;

namespace Idukki.DevTools
{
    /// <summary>
    /// How warm the device is and what feeds it. A phone that is hot, or saves its battery, runs its chips slower, and then its times say nothing of the game.
    /// Android tells it; elsewhere only the battery is known.
    /// </summary>
    static class Warmth
    {
        public static string Now()
        {
            string battery =
                SystemInfo.batteryLevel < 0f ? "no battery" : $"battery {SystemInfo.batteryLevel * 100f:0} % ({SystemInfo.batteryStatus})";
            return battery + OfThePhone();
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static readonly string[] s_held = { "not held back", "light", "moderate", "severe", "critical", "emergency", "shutting down" };

        static string OfThePhone()
        {
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using AndroidJavaObject game = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var power = game.Call<AndroidJavaObject>("getSystemService", "power");
                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                string held = "not told";
                if (version.GetStatic<int>("SDK_INT") >= 29)
                {
                    held = s_held[Mathf.Clamp(power.Call<int>("getCurrentThermalStatus"), 0, s_held.Length - 1)];
                }

                bool saves = power.Call<bool>("isPowerSaveMode");
                return $", {Degrees(game)}, slowed by heat: {held}, battery saver {(saves ? "ON" : "off")}";
            }
            catch (System.Exception e)
            {
                return ", heat not known (" + e.GetType().Name + ")"; // a phone that does not tell must not end the measurement
            }
        }

        static string Degrees(AndroidJavaObject game)
        {
            try
            {
                using var asks = new AndroidJavaObject("android.content.IntentFilter", "android.intent.action.BATTERY_CHANGED");
                using var tells = game.Call<AndroidJavaObject>("registerReceiver", null, asks);
                return $"{tells.Call<int>("getIntExtra", "temperature", 0) / 10f:0.0} degrees";
            }
            catch (System.Exception)
            {
                return "degrees not told";
            }
        }
#else
        static string OfThePhone() => "";
#endif
    }
}
