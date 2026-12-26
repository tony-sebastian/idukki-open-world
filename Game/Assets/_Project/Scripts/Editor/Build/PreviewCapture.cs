using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Idukki.Editor.Build
{
    /// <summary>Renders still previews of the build scene to &lt;repo&gt;/Builds/Previews so changes can be reviewed without running the game.</summary>
    public static class PreviewCapture
    {
        [MenuItem("Idukki/Build/Capture Previews")]
        public static void Capture()
        {
            try
            {
                EditorSceneManager.OpenScene(EditorBuildSettings.scenes[0].path);
                var cam = Camera.main; var car = GameObject.Find("PF_Jeep_Placeholder").transform;
                string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "Previews")); Directory.CreateDirectory(dir);
                (Vector3 off, Vector3 look)[] shots = { (new Vector3(-4.5f, 3f, -8.5f), new Vector3(0, 1, 6)), (new Vector3(7, 2.2f, 9), new Vector3(0, 1, 0)), (new Vector3(0, 120, -220), new Vector3(0, 0, 150)), (new Vector3(-300, 420, -500), new Vector3(0, 0, 300)) };
                for (int i = 0; i < shots.Length; i++)
                {
                    cam.transform.position = car.position + car.rotation * shots[i].off; cam.transform.LookAt(car.position + car.rotation * shots[i].look);
                    var rt = new RenderTexture(1600, 900, 24); cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
                    var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
                    File.WriteAllBytes(Path.Combine(dir, "preview_" + i + ".png"), tex.EncodeToPNG()); cam.targetTexture = null; RenderTexture.active = null;
                }
                Debug.Log("IDUKKI_PREVIEW_OK"); if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (System.Exception e) { Debug.LogError("IDUKKI_FAIL " + e); if (Application.isBatchMode) EditorApplication.Exit(3); }
        }
    }
}
