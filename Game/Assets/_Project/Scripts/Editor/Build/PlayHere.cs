using Idukki.Editor.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.Build
{
    /// <summary>Starts the game in the editor, with the start options of the command line: for measuring what a built game would (-idukki-phone -idukki-cost
    /// 1,4).</summary>
    public static class PlayHere
    {
        public static void Begin()
        {
            WorldScenes.OpenStart();

            // A computer's build does not hold what a phone draws with; the editor can take it up. (Not to be saved: git checkout Game/ProjectSettings.)
            bool phone = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-idukki-phone") >= 0;
            if (phone)
            {
                QualitySettings.renderPipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            }

            EditorApplication.EnterPlaymode();
        }
    }
}
