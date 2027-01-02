using OpenWorld.Rules.Body;
using OpenWorld.Rules.OnFoot;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class JumpPreview
    {
        sealed class ShownRow
        {
            readonly Transform _he;
            readonly Animator _animator;
            readonly Camera _eye;
            readonly Texture2D _sheet;
            readonly int _row;
            readonly float _along;
            readonly float _height;

            public ShownRow(Transform he, Animator animator, Camera eye, Texture2D sheet, int row, float along, float height)
            {
                _he = he;
                _animator = animator;
                _eye = eye;
                _sheet = sheet;
                _row = row;
                _along = along;
                _height = height;
            }

            public void Run()
            {
                Draw();
            }

            void Draw()
            {
                var shown = new ShownJump();
                string now = null;
                float up = 0f;
                float high = 0f;
                float air = 0f;
                bool jumps = false;
                bool falls = false;
                _animator.Rebind();
                _animator.SetFloat("ActSpeed", 1f);
                _animator.SetFloat("Speed", _along);
                _animator.Update(1.3f);
                for (int i = 0; i < Columns * Every; i++)
                {
                    DrawMoment(i, ref up, ref jumps, ref falls, ref high, ref air, shown, ref now);
                }
            }

            void DrawMoment(
                int i,
                ref float up,
                ref bool jumps,
                ref bool falls,
                ref float high,
                ref float air,
                ShownJump shown,
                ref string now
            )
            {
                if (i == Every)
                {
                    up = Mathf.Sqrt(2f * Gravity * _height);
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

                string wanted = shown.Step(Step, jumps, falls, _along, falls ? "Fall" : null);
                if (wanted != now)
                {
                    _animator.CrossFadeInFixedTime(wanted ?? "Locomotion", ShownMovement.Fade(now, wanted), 0, 0f);
                }

                now = wanted;
                _animator.SetFloat("ActSpeed", ShownMovement.Plays(wanted, 1f, _along));
                _animator.Update(Step);
                _he.SetPositionAndRotation(Vector3.up * high, Quaternion.identity);
                if (i % Every != 0)
                {
                    return;
                }

                GameObject frozen = CharacterPreview.Freeze(_he.gameObject);
                _eye.transform.position = new Vector3(5f, 1.2f, 0.4f);
                _eye.transform.LookAt(new Vector3(0f, 1.05f, 0f));
                _eye.Render();
                RenderTexture.active = _eye.targetTexture;
                _sheet.ReadPixels(new Rect(0, 0, Size, Size), i / Every * Size, _row * Size);
                RenderTexture.active = null;
                Object.DestroyImmediate(frozen);
            }
        }
    }
}
