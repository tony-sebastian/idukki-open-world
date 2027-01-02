using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenWorld.Player;
using UnityEngine;

namespace Idukki.Tests.Play
{
    public sealed partial class DrivingPlayTests
    {
        /// <summary>Notes the finished pose of a frame, after everything that moves him, and takes the picture of that same pose.</summary>
        [DefaultExecutionOrder(32000)]
        sealed class MotionNotes : MonoBehaviour
        {
            public Animator Body;
            public PlayerWalker Walker;
            public Camera Eye;
            public string Folder;
            public int Every = 2;
            public System.Action<Camera> Aim;
            public float Floor;
            Transform[] _bones;
            readonly List<float> _all = new List<float>();
            int _frame;
            int _pictures;
            RenderTexture _target;
            Texture2D _shot;
            public static readonly HumanBodyBones[] Bones = Enumerable
                .Range(0, (int)HumanBodyBones.LastBone)
                .Select(i => (HumanBodyBones)i)
                .ToArray();
            static readonly float[] s_noBone = new[] { 0f, 0f, 0f, 0f, 0f, 0f, 0f };

            public void Begin(string folder)
            {
                Folder = folder;
                Directory.CreateDirectory(folder);
                foreach (string old in Directory.GetFiles(folder))
                {
                    File.Delete(old);
                }

                _bones = Bones.Select(b => Body.GetBoneTransform(b)).ToArray();
                _all.Clear();
                _frame = _pictures = 0;
                _target ??= new RenderTexture(848, 480, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                _shot = _shot ? _shot : new Texture2D(848, 480, TextureFormat.RGB24, false);
                enabled = true;
            }

            void LateUpdate()
            {
                if (_bones == null)
                {
                    return;
                }

                NoteHim();
                foreach (Transform b in _bones)
                {
                    NoteBone(b);
                }

                if (Eye && _frame++ % Every == 0)
                {
                    TakePicture();
                }
            }

            void NoteHim()
            {
                Vector3 body = Body.transform.position;
                Vector3 walker = Walker.transform.position;
                Vector3 v = Walker.Velocity;
                float yaw = Body.transform.eulerAngles.y;
                _all.AddRange(
                    new[] { Time.time, Time.deltaTime, body.x, body.y, body.z, yaw, walker.x, walker.y, walker.z, v.x, v.y, v.z }
                );
                _all.AddRange(new[] { Body.speed, (float)Walker.Now, Floor });
            }

            void NoteBone(Transform bone)
            {
                if (!bone)
                {
                    _all.AddRange(s_noBone);
                    return;
                }

                Vector3 p = bone.position;
                Quaternion q = bone.localRotation;
                _all.AddRange(new[] { p.x, p.y, p.z, q.x, q.y, q.z, q.w });
            }

            void TakePicture()
            {
                Aim?.Invoke(Eye);
                Eye.targetTexture = _target;
                Eye.Render();
                RenderTexture.active = _target;
                _shot.ReadPixels(new Rect(0, 0, 848, 480), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes($"{Folder}/{_pictures++:0000}.jpg", _shot.EncodeToJPG(93));
            }

            public void End()
            {
                enabled = false;
                if (_bones == null)
                {
                    return;
                }

                var bytes = new byte[_all.Count * 4];
                System.Buffer.BlockCopy(_all.ToArray(), 0, bytes, 0, bytes.Length);
                File.WriteAllBytes(Folder + "/bones.f32", bytes);
                File.WriteAllText(
                    Folder + "/bones.txt",
                    "time dt bx by bz yaw wx wy wz vx vy vz play now floor " + string.Join(" ", Bones.Select(b => b.ToString()))
                );
                _bones = null;
            }
        }
    }
}
