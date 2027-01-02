using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>
    /// How it is outside just now, for whoever only reads it: weather, hour, and whether there is ground. Asked in one place, so that nobody else has to know
    /// who keeps the weather or whether anybody does: without them (in the editor, in a test, in a picture of one thing) it is a fine, dry noon on firm
    /// ground.
    /// </summary>
    public static class Outside
    {
        const float Noon = 12f;

        public static float Rain => Weather.Instance ? Weather.Instance.Raining : 0f;
        public static float Wet => Weather.Instance ? Weather.Instance.Wet : 0f;
        public static float Darkens => Weather.Instance ? Weather.Instance.Darkness : 0f;
        public static float Wind => Weather.Instance ? Weather.Instance.Wind : 1f;

        /// <summary>He who looks has a roof over him.</summary>
        public static bool Roofed => Weather.Instance && Weather.Instance.Sheltered;

        public static float Hour => Daylight.Instance ? Daylight.Instance.Hour : Noon;

        /// <summary>How late it is for being about, 0 to 1.</summary>
        public static float Late => Daylight.Instance ? Daylight.Instance.Late : 0f;

        /// <summary>There is ground where he is.</summary>
        public static bool GroundIsThere => !WorldStreamer.Instance || WorldStreamer.Instance.Ready;

        /// <summary>The ground there is loaded.</summary>
        public static bool Loaded(Vector3 at) => !WorldStreamer.Instance || WorldStreamer.Instance.IsLoaded(at);

        /// <summary>Everything round him has come, and the world keeps it.</summary>
        public static bool Settled => WorldStreamer.Instance && WorldStreamer.Instance.Settled;
    }
}
