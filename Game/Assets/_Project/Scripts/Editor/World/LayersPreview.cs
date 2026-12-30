using System.Collections.Generic;
using System.IO;
using Idukki.People;
using Idukki.Rules.Dress;
using UnityEngine;
using UnityEngine.Playables;

namespace Idukki.Editor.World
{
    /// <summary>
    /// The layers test (asked for by the owner, 2026-12-31 02:38): every layer of his clothes in a flat colour of its own, the shirt among them, photographed from all sides
    /// through the whole movement, and once more without the mundu. Where the mundu's first part covers the shirt, or his boxer is seen at all, something is wrong;
    /// Tools/dev/layers_check.py counts it and marks the places. The colours are for this test only.
    /// </summary>
    public static class LayersPreview
    {
        const int Width = 400;
        const int Height = 480;
        const int Views = 8;
        const float OutsideOnly = 2f;          // which side of a surface is left out, as Unity counts them
        const float InsideOnly = 1f;
        const float Sitting = -1f;          // among the speeds: he sits at the wheel
        const float FirstPart = 0.42f;          // of the cloth, from the waist down: what stays round him; it turns over at 0.44 at the earliest

        static readonly Color32 s_shirt = new(60, 110, 230, 255);
        static readonly Color32 s_shirtInside = new(60, 220, 230, 255);
        static readonly Color32 s_firstOutside = new(230, 40, 40, 255);
        static readonly Color32 s_firstInside = new(250, 140, 200, 255);
        static readonly Color32 s_foldOutside = new(250, 160, 40, 255);
        static readonly Color32 s_foldInside = new(250, 235, 90, 255);
        static readonly Color32 s_boxer = new(0, 0, 0, 255);
        static readonly Color32 s_skin = new(130, 90, 60, 255);
        static readonly Color32 s_other = new(90, 160, 90, 255);

        /// <summary>Writes Builds/Previews/layers_up.png, layers_up_shirt.png and the same for letting down: a row for each side he is seen from, a column for each moment.</summary>
        public static void Run()
        {
            int moments = int.TryParse(System.Environment.GetEnvironmentVariable("IDUKKI_MOMENTS"), out int asked) ? asked : 14;
            Directory.CreateDirectory("Builds/Previews");
            foreach (bool up in new[] { true, false })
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
                var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 1 };
                eye.targetTexture = target;
                eye.aspect = Width / (float)Height;
                eye.clearFlags = CameraClearFlags.SolidColor;
                eye.backgroundColor = new Color32(200, 205, 210, 255);
                var all = new Texture2D(Width * moments, Height * Views, TextureFormat.RGB24, false);
                var bare = new Texture2D(Width * moments, Height * Views, TextureFormat.RGB24, false);
                eye.Render();
                for (int i = 0; i < moments; i++)
                {
                    float part = 0.999f * i / (moments - 1f);
                    if (i > 0) worn.Pass(0.999f / (moments - 1f) * (up ? Folding.UpSeconds : Folding.DownSeconds), 0f);
                    movement.ShowAt(up, true, part);
                    GameObject frozen = CharacterPreview.Freeze(person);
                    Transform cloth = person.transform.Find("MunduMoving");
                    if (i == 0 || i == moments / 2)
                    {
                        foreach (Transform bone in person.GetComponentsInChildren<Transform>())
                        {
                            if (bone.name.EndsWith("Hips")) Debug.Log($"IDUKKI_LAYERS {(up ? "up" : "down")} {i} {bone.name} at {bone.position.x:0.0000} {bone.position.y:0.0000} {bone.position.z:0.0000}");
                        }

                        foreach (SkinnedMeshRenderer skin in person.GetComponentsInChildren<SkinnedMeshRenderer>())
                        {
                            var shapes = new System.Text.StringBuilder();
                            for (int k = 0; k < skin.sharedMesh.blendShapeCount; k++) if (skin.GetBlendShapeWeight(k) > 0f) shapes.Append(' ').Append(skin.sharedMesh.GetBlendShapeName(k));
                            Debug.Log($"IDUKKI_LAYERS   {skin.name}{shapes}");
                        }
                    }

                    Colour(frozen, cloth);
                    Photograph(eye, target, all, i);
                    cloth.gameObject.SetActive(false);
                    foreach (Renderer other in frozen.GetComponentsInChildren<Renderer>()) if (other.name.StartsWith("Mundu")) other.enabled = false;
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

            Debug.Log("IDUKKI_PERSON layers");
        }

        /// <summary>The same as he stands, walks, jogs and runs, let down (layers_down_way.png) and folded (layers_up_way.png): two moments of each and more of the faster ones.</summary>
        public static void Moving()
        {
            Directory.CreateDirectory("Builds/Previews");
            float[] speeds = { 0f, 1.45f, 2.7f, 4f, Sitting };
            const int each = 4;
            var sitting = UnityEditor.AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Characters/Human_A/Animations/ANIM_Human_Drive.fbx");
            AnimationClip drive = System.Array.Find(sitting, asset => asset is AnimationClip clip && !clip.name.StartsWith("__")) as AnimationClip;
            foreach (bool folded in new[] { false, true })
            {
                CharacterPreview.Stage(out GameObject person, out Camera eye);
                var animator = person.GetComponent<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.Rebind();
                var worn = person.GetComponent<Mundu>();
                worn.Have(true, true);
                worn.Wear(folded);
                var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 1 };
                eye.targetTexture = target;
                eye.aspect = Width / (float)Height;
                eye.clearFlags = CameraClearFlags.SolidColor;
                eye.backgroundColor = new Color32(200, 205, 210, 255);
                int columns = speeds.Length * each;
                var all = new Texture2D(Width * columns, Height * Views, TextureFormat.RGB24, false);
                var bare = new Texture2D(Width * columns, Height * Views, TextureFormat.RGB24, false);
                eye.Render();
                for (int i = 0; i < columns; i++)
                {
                    bool sits = speeds[i / each] < 0f;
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
                        if (i % each == 1 && folded) Say(person.transform, "LeftUpLeg", "LeftLeg", "LeftFoot", "RightUpLeg", "RightLeg", "RightFoot", "Hips", "Spine", "Spine1");
                    }

                    if (i % each == 0 && !sits)
                    {
                        animator.SetFloat("Speed", speeds[i / each]);
                        animator.Update(0f);
                        animator.Update(1.5f);
                    }

                    if (!sits) animator.Update(Mathf.Max(0.2f, animator.GetCurrentAnimatorStateInfo(0).length) / each);
                    person.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    GameObject frozen = CharacterPreview.Freeze(person);
                    Colour(frozen, null);
                    Photograph(eye, target, all, i);
                    foreach (Renderer other in frozen.GetComponentsInChildren<Renderer>()) if (other.name.StartsWith("Mundu")) other.enabled = false;
                    Photograph(eye, target, bare, i);
                    Object.DestroyImmediate(frozen);
                }

                RenderTexture.active = null;
                all.Apply();
                bare.Apply();
                string name = folded ? "up_way" : "down_way";
                File.WriteAllBytes($"Builds/Previews/layers_{name}.png", all.EncodeToPNG());
                File.WriteAllBytes($"Builds/Previews/layers_{name}_shirt.png", bare.EncodeToPNG());
            }

            Debug.Log("IDUKKI_PERSON moving");
        }

        // Where these bones are and which way they lie: the cloth for a pose is worked out from the very pose (Making~/mundu/sit_pose.py).
        static void Say(Transform person, params string[] names)
        {
            foreach (Transform bone in person.GetComponentsInChildren<Transform>())
            {
                if (System.Array.IndexOf(names, bone.name.Substring(bone.name.IndexOf(':') + 1)) < 0) continue;
                Vector3 at = person.InverseTransformPoint(bone.position);
                Debug.Log($"IDUKKI_POSE {bone.name} {at.x:0.0000} {at.y:0.0000} {at.z:0.0000}");
            }
        }

        static void Photograph(Camera eye, RenderTexture target, Texture2D sheet, int column)
        {
            for (int view = 0; view < Views; view++)
            {
                eye.transform.position = Quaternion.Euler(0f, view * 360f / Views, 0f) * new Vector3(0f, 0.95f, 2.6f);
                eye.transform.LookAt(new Vector3(0f, 0.80f, 0f));
                eye.Render();
                RenderTexture.active = target;
                sheet.ReadPixels(new Rect(0, 0, Width, Height), column * Width, (Views - 1 - view) * Height);
            }
        }

        static void Colour(GameObject frozen, Transform cloth)
        {
            foreach (MeshRenderer part in frozen.GetComponentsInChildren<MeshRenderer>())
            {
                Color32 colour = part.name.StartsWith("Clothes") ? s_shirt : part.name.StartsWith("Boxer") ? s_boxer
                    : part.name.StartsWith("MunduDown") ? s_firstOutside : part.name.StartsWith("Mundu") ? s_foldInside
                    : part.name.StartsWith("Body") || part.name.StartsWith("Head") ? s_skin : s_other;
                var flat = new Material[part.sharedMaterials.Length];
                for (int i = 0; i < flat.Length; i++) flat[i] = Flat(colour, part.name.StartsWith("Mundu") ? 0f : OutsideOnly);
                part.sharedMaterials = flat;
                if (!part.name.StartsWith("Clothes")) continue;
                var lining = new GameObject("Lining");          // the shirt's inside, in a colour of its own
                lining.transform.SetParent(part.transform, false);
                lining.AddComponent<MeshFilter>().sharedMesh = part.GetComponent<MeshFilter>().sharedMesh;
                var inside = new Material[flat.Length];
                for (int i = 0; i < inside.Length; i++) inside[i] = Flat(s_shirtInside, InsideOnly);
                lining.AddComponent<MeshRenderer>().sharedMaterials = inside;
            }

            if (!cloth) return;
            var mesh = cloth.GetComponent<MeshFilter>().sharedMesh;
            var renderer = cloth.GetComponent<MeshRenderer>();
            if (mesh.subMeshCount == 1)
            {
                int[] corners = mesh.triangles;
                int side = mesh.vertexCount / 2;
                Vector2[] places = mesh.uv;
                var sorted = new List<int>[] { new(), new(), new(), new() };
                for (int t = 0; t < corners.Length; t += 3)
                {
                    int kind = (corners[t] < side ? 0 : 1) + (1f - places[corners[t]].y < FirstPart ? 0 : 2);
                    sorted[kind].Add(corners[t]);
                    sorted[kind].Add(corners[t + 1]);
                    sorted[kind].Add(corners[t + 2]);
                }

                mesh.subMeshCount = 4;
                for (int k = 0; k < 4; k++) mesh.SetTriangles(sorted[k], k, false);
            }

            renderer.sharedMaterials = new[] { Flat(s_firstOutside, OutsideOnly), Flat(s_firstInside, OutsideOnly), Flat(s_foldOutside, OutsideOnly), Flat(s_foldInside, OutsideOnly) };
        }

        static Material Flat(Color32 colour, float hidden)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetColor("_BaseColor", colour);
            material.SetFloat("_Cull", hidden);
            return material;
        }
    }
}
