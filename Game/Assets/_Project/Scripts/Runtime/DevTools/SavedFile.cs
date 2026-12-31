using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Idukki.DevTools
{
    /// <summary>Writes a text file where the player finds it: on a phone in its Downloads (no permission is needed for that since Android 10), elsewhere beside the game's saves.</summary>
    public static class SavedFile
    {
        const string PhoneFolder = "Download/Kunnimanikkavu";

        /// <returns>Where it lies, in words for the player.</returns>
        public static string Keep(string name, string text)
        {
            try
            {
                return Application.platform == RuntimePlatform.Android ? InDownloads(name, text) : BesideTheSaves(name, text);
            }
            catch (Exception e)          // a full or locked phone must not stop the game for a report
            {
                Debug.LogWarning("IDUKKI_FILE not saved: " + e.Message);
                return BesideTheSaves(name, text);
            }
        }

        static string BesideTheSaves(string name, string text)
        {
            string folder = Path.Combine(Application.persistentDataPath, "Reports");
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, name);
            File.WriteAllText(path, text);
            return path;
        }

        static string InDownloads(string name, string text)
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using AndroidJavaObject resolver = activity.Call<AndroidJavaObject>("getContentResolver");
            using var downloads = new AndroidJavaClass("android.provider.MediaStore$Downloads");
            using AndroidJavaObject shelf = downloads.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI");
            using var about = new AndroidJavaObject("android.content.ContentValues");
            about.Call("put", "_display_name", name);
            about.Call("put", "mime_type", "text/plain");
            about.Call("put", "relative_path", PhoneFolder);
            using AndroidJavaObject file = resolver.Call<AndroidJavaObject>("insert", shelf, about);
            using AndroidJavaObject stream = resolver.Call<AndroidJavaObject>("openOutputStream", file);
            stream.Call("write", (sbyte[])(Array)Encoding.UTF8.GetBytes(text));
            stream.Call("close");
            return "Downloads > Kunnimanikkavu > " + name;
        }
    }
}
