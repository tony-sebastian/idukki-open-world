using System;
using System.IO;
using System.Text;
using Idukki.Diagnostics;
using UnityEngine;

namespace Idukki.DevTools
{
    /// <summary>Writes a text file where the player finds it: on a phone in its Downloads (no permission is needed for that since Android 10), on a computer in
    /// the folder
    /// Logs beside the game, where the log of the run lies too: whoever reports something sends that one folder.</summary>
    public static class SavedFile
    {
        const string PhoneFolder = "Download/Kunnimanikkavu";

        /// <summary>What a press does once a file is saved, in words.</summary>
        public static string WhatAPressDoes => Application.isMobilePlatform ? "Touch to close" : "Click to open the folder";

        /// <summary>Shows the player the folder with his files. Only a computer has a window for that.</summary>
        public static void ShowFolder()
        {
            if (!Application.isMobilePlatform && !Application.isBatchMode)
            {
                Application.OpenURL(new Uri(Folder).AbsoluteUri);
            }
        }

        static string Folder =>
            GameLog.FilePath != null ? Path.GetDirectoryName(GameLog.FilePath) : Path.Combine(Application.persistentDataPath, "Reports");

        /// <returns>Where it lies, in words for the player.</returns>
        public static string Keep(string name, string text)
        {
            try
            {
                return Application.platform == RuntimePlatform.Android ? InDownloads(name, text) : BesideTheLog(name, text);
            }
            catch (Exception e) // a full or locked phone must not stop the game for a report
            {
                Debug.LogWarning("IDUKKI_FILE not saved: " + e.Message);
                return BesideTheLog(name, text);
            }
        }

        static string BesideTheLog(string name, string text)
        {
            Directory.CreateDirectory(Folder);
            string path = Path.Combine(Folder, name);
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
