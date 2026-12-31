using Idukki.Editor.World;
using UnityEditor;

namespace Idukki.Editor.Build
{
    /// <summary>Starts the game in the editor, with the start options of the command line: for measuring what a built game would (-idukki-phone -idukki-cost 1,4).</summary>
    public static class PlayHere
    {
        public static void Begin()
        {
            WorldScenes.OpenStart();
            EditorApplication.EnterPlaymode();
        }
    }
}
