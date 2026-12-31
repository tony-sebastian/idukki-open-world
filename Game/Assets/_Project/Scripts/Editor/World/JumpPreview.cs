using System.IO;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>A jump where he stands and one at a run, as the game shows them, picture by picture from the side: Builds/Previews/jumps.png.</summary>
    public static partial class JumpPreview
    {
        const int Size = 300;
        const int Columns = 16;
        const int Every = 4; // of sixty a second
        const float Step = 1f / 60f;
        const float Gravity = 9.81f;

        public static void Run()
        {
            CharacterPreview.Stage(out GameObject he, out Camera eye);
            var animator = he.GetComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.applyRootMotion = false;
            var target = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            eye.targetTexture = target;
            eye.aspect = 1f;
            eye.fieldOfView = 30f;
            eye.Render();
            var sheet = new Texture2D(Size * Columns, Size * 2, TextureFormat.RGB24, false);
            Jump(he.transform, animator, eye, sheet, 1, 0f, 0.42f);
            Jump(he.transform, animator, eye, sheet, 0, 5.6f, 0.62f);
            sheet.Apply();
            Directory.CreateDirectory("Builds/Previews");
            File.WriteAllBytes("Builds/Previews/jumps.png", sheet.EncodeToPNG());
            Debug.Log("IDUKKI_PERSON jumps");
        }

        static void Jump(Transform he, Animator animator, Camera eye, Texture2D sheet, int row, float along, float height) =>
            new ShownRow(he, animator, eye, sheet, row, along, height).Run();
    }
}
