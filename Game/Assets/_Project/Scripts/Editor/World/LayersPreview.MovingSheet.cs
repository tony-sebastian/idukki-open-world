using System.IO;
using Idukki.People;
using UnityEngine;
using UnityEngine.Playables;
using StringComparison = System.StringComparison;

namespace Idukki.Editor.World
{
    public static partial class LayersPreview
    {
        static class MovingSheet
        {
            const int each = 4;

            public static void Run()
            {
                DrawSpeeds();
            }

            static void DrawSpeeds()
            {
                Directory.CreateDirectory("Builds/Previews");
                float[] speeds = { 0f, 1.45f, 2.7f, 4f, Sitting };
                var sitting = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(
                    "Assets/_Project/Art/Characters/Human_A/Animations/ANIM_Human_Drive.fbx"
                );
                AnimationClip drive =
                    System.Array.Find(sitting, asset =>
                        asset is AnimationClip clip && !clip.name.StartsWith("__", StringComparison.Ordinal)
                    ) as AnimationClip;
                foreach (bool folded in new[] { false, true })
                {
                    DrawSpeed(folded, speeds, drive);
                }

                Debug.Log("IDUKKI_PERSON moving");
            }

            static void DrawSpeed(bool folded, float[] speeds, AnimationClip drive)
            {
                CharacterPreview.Stage(out GameObject person, out Camera eye);
                var animator = person.GetComponent<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.Rebind();
                var worn = person.GetComponent<Mundu>();
                worn.Have(true, true);
                worn.Wear(folded);
                RenderTexture target = SetCamera(eye);
                int columns = speeds.Length * each;
                var all = new Texture2D(Width * columns, Height * Views, TextureFormat.RGB24, false);
                var bare = new Texture2D(Width * columns, Height * Views, TextureFormat.RGB24, false);
                eye.Render();
                for (int i = 0; i < columns; i++)
                {
                    bool sits = speeds[i / each] < 0f;
                    SitDown(folded, drive, person, animator, worn, i, sits);

                    if (i % each == 0 && !sits)
                    {
                        animator.SetFloat("Speed", speeds[i / each]);
                        animator.Update(0f);
                        animator.Update(1.5f);
                    }

                    if (!sits)
                    {
                        animator.Update(Mathf.Max(0.2f, animator.GetCurrentAnimatorStateInfo(0).length) / each);
                    }

                    person.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    GameObject frozen = CharacterPreview.Freeze(person);
                    Colour(frozen, null);
                    Photograph(eye, target, all, i);
                    foreach (Renderer other in frozen.GetComponentsInChildren<Renderer>())
                    {
                        if (other.name.StartsWith("Mundu", StringComparison.Ordinal))
                        {
                            other.enabled = false;
                        }
                    }

                    Photograph(eye, target, bare, i);
                    Object.DestroyImmediate(frozen);
                }

                SaveBoth(folded, all, bare);
            }

            static void SaveBoth(bool folded, Texture2D all, Texture2D bare)
            {
                RenderTexture.active = null;
                all.Apply();
                bare.Apply();
                string name = folded ? "up_way" : "down_way";
                File.WriteAllBytes($"Builds/Previews/layers_{name}.png", all.EncodeToPNG());
                File.WriteAllBytes($"Builds/Previews/layers_{name}_shirt.png", bare.EncodeToPNG());
            }

            static RenderTexture SetCamera(Camera eye)
            {
                var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                {
                    antiAliasing = 1,
                };
                eye.targetTexture = target;
                eye.aspect = Width / (float)Height;
                eye.clearFlags = CameraClearFlags.SolidColor;
                eye.backgroundColor = new Color32(200, 205, 210, 255);
                return target;
            }

            static void SitDown(bool folded, AnimationClip drive, GameObject person, Animator animator, Mundu worn, int i, bool sits)
            {
                if (sits)
                {
                    worn.Sit(true);
                    var graph = UnityEngine.Playables.PlayableGraph.Create("sitting");
                    graph.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.Manual);
                    var playing = UnityEngine.Animations.AnimationClipPlayable.Create(graph, drive);
                    UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "out", animator).SetSourcePlayable(playing);
                    playing.SetTime(drive.length * (i % each + 0.5f) / each);
                    graph.Evaluate(0f);
                    graph.Destroy();
                    if (i % each == 1 && folded)
                    {
                        Say(
                            person.transform,
                            "LeftUpLeg",
                            "LeftLeg",
                            "LeftFoot",
                            "RightUpLeg",
                            "RightLeg",
                            "RightFoot",
                            "Hips",
                            "Spine",
                            "Spine1"
                        );
                    }
                }
            }
        }
    }
}
