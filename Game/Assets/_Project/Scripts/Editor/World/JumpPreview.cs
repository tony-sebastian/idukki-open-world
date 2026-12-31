using System.IO;
using Idukki.Rules.Body;
using Idukki.Rules.OnFoot;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>A jump where he stands and one at a run, as the game shows them, picture by picture from the side: Builds/Previews/jumps.png.</summary>
    public static class JumpPreview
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

        static void Jump(Transform he, Animator animator, Camera eye, Texture2D sheet, int row, float along, float height)
        {
            var shown = new ShownJump();
            string now = null;
            float up = 0f;
            float high = 0f;
            float air = 0f;
            bool jumps = false;
            bool falls = false;
            animator.Rebind();
            animator.SetFloat("ActSpeed", 1f);
            animator.SetFloat("Speed", along);
            animator.Update(1.3f);
            for (int i = 0; i < Columns * Every; i++)
            {
                if (i == Every)
                {
                    up = Mathf.Sqrt(2f * Gravity * height);
                    jumps = true;
                }

                if (jumps || falls)
                {
                    up -= Gravity * Step;
                    high += up * Step;
                    air += Step;
                    if (Stride.IsFalling(air, up))
                    {
                        falls = true;
                        jumps = false;
                    }

                    if (high <= 0f)
                    {
                        high = 0f;
                        jumps = falls = false;
                    }
                }

                string wanted = shown.Step(Step, jumps, falls, along, falls ? "Fall" : null);
                if (wanted != now)
                {
                    animator.CrossFadeInFixedTime(wanted ?? "Locomotion", ShownMovement.Fade(now, wanted), 0, 0f);
                }

                now = wanted;
                animator.SetFloat("ActSpeed", ShownMovement.Plays(wanted, 1f, along));
                animator.Update(Step);
                he.SetPositionAndRotation(Vector3.up * high, Quaternion.identity);
                if (i % Every != 0)
                {
                    continue;
                }

                GameObject frozen = CharacterPreview.Freeze(he.gameObject);
                eye.transform.position = new Vector3(5f, 1.2f, 0.4f);
                eye.transform.LookAt(new Vector3(0f, 1.05f, 0f));
                eye.Render();
                RenderTexture.active = eye.targetTexture;
                sheet.ReadPixels(new Rect(0, 0, Size, Size), i / Every * Size, row * Size);
                RenderTexture.active = null;
                Object.DestroyImmediate(frozen);
            }
        }
    }
}
