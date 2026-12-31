using System.IO;
using Idukki.People;
using Idukki.Rules.Dress;
using UnityEngine;
using StringComparison = System.StringComparison;

namespace Idukki.Editor.World
{
    public static partial class LayersPreview
    {
        static class FoldingSheet
        {
            public static void Run()
            {
                Draw();
            }

            static void Draw()
            {
                int moments = int.TryParse(System.Environment.GetEnvironmentVariable("IDUKKI_MOMENTS"), out int asked) ? asked : 14;
                Directory.CreateDirectory("Builds/Previews");
                foreach (bool up in new[] { true, false })
                {
                    DrawOneWay(up, moments);
                }

                Debug.Log("IDUKKI_PERSON layers");
            }

            static void DrawOneWay(bool up, int moments)
            {
                CharacterPreview.Stage(out GameObject person, out Camera eye);
                var animator = person.GetComponent<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.Rebind();
                animator.Update(0f);
                animator.Update(1f);
                person.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var worn = person.GetComponent<Mundu>();
                worn.Have(true, true);
                worn.Wear(!up);
                worn.BeginToFold(up);
                var movement = person.GetComponent<MunduMovement>();
                RenderTexture target = SetCamera(eye);
                var all = new Texture2D(Width * moments, Height * Views, TextureFormat.RGB24, false);
                var bare = new Texture2D(Width * moments, Height * Views, TextureFormat.RGB24, false);
                eye.Render();
                for (int i = 0; i < moments; i++)
                {
                    float part = 0.999f * i / (moments - 1f);
                    if (i > 0)
                    {
                        worn.Pass(0.999f / (moments - 1f) * (up ? Folding.UpSeconds : Folding.DownSeconds));
                    }

                    movement.ShowAt(up, true, part);
                    GameObject frozen = CharacterPreview.Freeze(person);
                    Transform cloth = person.transform.Find("MunduMoving");
                    SayWhereHeStands(up, moments, person, i);

                    Colour(frozen, cloth);
                    Photograph(eye, target, all, i);
                    cloth.gameObject.SetActive(false);
                    foreach (Renderer other in frozen.GetComponentsInChildren<Renderer>())
                    {
                        if (other.name.StartsWith("Mundu", StringComparison.Ordinal))
                        {
                            other.enabled = false;
                        }
                    }

                    Photograph(eye, target, bare, i);
                    cloth.gameObject.SetActive(true);
                    Object.DestroyImmediate(frozen);
                }

                RenderTexture.active = null;
                all.Apply();
                bare.Apply();
                string name = up ? "up" : "down";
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

            static void SayWhereHeStands(bool up, int moments, GameObject person, int i)
            {
                if (i == 0 || i == moments / 2)
                {
                    foreach (Transform bone in person.GetComponentsInChildren<Transform>())
                    {
                        if (bone.name.EndsWith("Hips", StringComparison.Ordinal))
                        {
                            Debug.Log(
                                $"IDUKKI_LAYERS {(up ? "up" : "down")} {i} {bone.name} at {bone.position.x:0.0000} {bone.position.y:0.0000} "
                                    + $"{bone.position.z:0.0000}"
                            );
                        }
                    }

                    foreach (SkinnedMeshRenderer skin in person.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        var shapes = new System.Text.StringBuilder();
                        for (int k = 0; k < skin.sharedMesh.blendShapeCount; k++)
                        {
                            if (skin.GetBlendShapeWeight(k) > 0f)
                            {
                                shapes.Append(' ').Append(skin.sharedMesh.GetBlendShapeName(k));
                            }
                        }

                        Debug.Log($"IDUKKI_LAYERS   {skin.name}{shapes}");
                    }
                }
            }
        }
    }
}
