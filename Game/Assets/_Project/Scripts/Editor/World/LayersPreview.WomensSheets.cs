using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using StringComparison = System.StringComparison;

namespace Idukki.Editor.World
{
    public static partial class LayersPreview
    {
        static class WomensSheets
        {
            const int high = 560;
            const int wide = 420;

            public static void Run()
            {
                DrawAll();
            }

            static void DrawAll()
            {
                (string state, int moments, float speed)[] does =
                {
                    ("Locomotion", 1, 0f),
                    ("Locomotion", 6, 1.3f),
                    ("Locomotion", 6, 3.5f),
                    ("Chat", 2, 0f),
                    ("Phone", 1, 0f),
                    ("FoldArms", 1, 0f),
                    ("Drink", 2, 0f),
                    ("Sit", 1, 0f),
                    ("SitTalk", 1, 0f),
                    ("Sweep", 3, 0f),
                    ("Drive", 1, 0f),
                    ("Death", 3, 0f),
                    ("Limps", 3, 1f),
                    ("Limps", 3, 2.2f),
                    ("HoldsHisArm", 2, 1.5f),
                };
                // struck, falling, dying, getting up
                does = does.Concat(System.Enum.GetNames(typeof(Idukki.Rules.People.Taken)).Select(taken => (taken, 4, 0f))).ToArray();
                string only = System.Environment.GetEnvironmentVariable("IDUKKI_ONLY") ?? "";
                foreach (string who in PeopleFactory.LibraryWomenNames)
                {
                    DrawWoman(only, who, does);
                }

                Debug.Log("IDUKKI_PERSON women's layers");
            }

            static void DrawWoman(string only, string who, (string state, int moments, float speed)[] does)
            {
                if (only.Length > 0 && !only.Contains(who))
                {
                    return;
                }

                CharacterPreview.Stage(out GameObject man, out Camera eye);
                Object.DestroyImmediate(man);
                Idukki.Editor.Art.MaterialLibrary.Begin(WorldBuild.Gen);
                var human = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/_Project/Generated/Characters/PF_Character_Human_A.prefab"
                );
                GameObject her = PeopleFactory.SomebodyForALook(WorldBuild.Gen, human, who);
                var animator = her.GetComponent<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.applyRootMotion = false;
                animator.Rebind();
                animator.SetFloat("ActSpeed", 1f);
                string folder = "Builds/Previews/women/" + who;
                Directory.CreateDirectory(folder);
                foreach (string old in Directory.GetFiles(folder, "*.png"))
                {
                    File.Delete(old);
                }

                List<(string name, Color32 colour)> layers;
                string[] pieces;
                Color32[] colours;
                NameTheColours(who, folder, out layers, out pieces, out colours);
                var target = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                {
                    antiAliasing = 1,
                };
                eye.targetTexture = target;
                eye.aspect = wide / (float)high;
                eye.clearFlags = CameraClearFlags.SolidColor;
                eye.backgroundColor = layers[0].colour;
                Object.DestroyImmediate(GameObject.Find("Plane"));
                eye.Render();
                var picture = new Texture2D(wide, high, TextureFormat.RGB24, false);
                foreach ((string state, int moments, float speed) in does)
                {
                    animator.SetFloat("Speed", speed);
                    animator.Play(state, 0, 0f);
                    animator.Update(0f);
                    if (speed > 0f)
                    {
                        animator.Update(1.5f);
                    }

                    float length = Mathf.Clamp(animator.GetCurrentAnimatorStateInfo(0).length, 0.2f, 4f);
                    PhotographMoments(eye, her, animator, folder, pieces, colours, target, picture, state, moments, speed, length);
                }

                RenderTexture.active = null;
                Debug.Log($"IDUKKI_LAYERS {who} photographed");
            }

            static void PhotographMoments(
                Camera eye,
                GameObject her,
                Animator animator,
                string folder,
                string[] pieces,
                Color32[] colours,
                RenderTexture target,
                Texture2D picture,
                string state,
                int moments,
                float speed,
                float length
            )
            {
                for (int i = 0; i < moments; i++)
                {
                    animator.Update(length * 0.98f / moments);
                    her.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    GameObject frozen = CharacterPreview.Freeze(her);
                    foreach (MeshRenderer part in frozen.GetComponentsInChildren<MeshRenderer>())
                    {
                        PaintFlat(part, colours, pieces);
                    }

                    PhotographRound(eye, folder, target, picture, state, speed, i, frozen);

                    Object.DestroyImmediate(frozen);
                }
            }

            static void PhotographRound(
                Camera eye,
                string folder,
                RenderTexture target,
                Texture2D picture,
                string state,
                float speed,
                int i,
                GameObject frozen
            )
            {
                for (int view = 0; view < Views; view++)
                {
                    Vector3 middle = frozen.GetComponentInChildren<MeshRenderer>().bounds.center;
                    eye.transform.position = middle + Quaternion.Euler(0f, view * 360f / Views, 0f) * new Vector3(0f, 0.25f, 4.6f);
                    eye.transform.LookAt(middle);
                    eye.Render();
                    RenderTexture.active = target;
                    picture.ReadPixels(new Rect(0, 0, wide, high), 0, 0);
                    string what =
                        state == "Locomotion"
                            ? speed == 0f
                                ? "stands"
                                : speed < 2f
                                    ? "walks"
                                    : "runs"
                            : state.ToLowerInvariant();
                    File.WriteAllBytes($"{folder}/layer_{what}_{i}_{view}.png", picture.EncodeToPNG());
                }
            }

            static void PaintFlat(MeshRenderer part, Color32[] colours, string[] pieces)
            {
                var flat = new Material[part.sharedMaterials.Length];
                for (int k = 0; k < flat.Length; k++)
                {
                    Color32 colour =
                        part.name.StartsWith("Clothes", StringComparison.Ordinal) ? colours[Mathf.Min(k, pieces.Length - 1)]
                        : part.name.StartsWith("Shoes", StringComparison.Ordinal) ? s_other
                        : s_skin;
                    flat[k] = Flat(colour, part.name.StartsWith("Clothes", StringComparison.Ordinal) ? 0f : OutsideOnly);
                }

                part.sharedMaterials = flat;
            }

            static void NameTheColours(
                string who,
                string folder,
                out List<(string name, Color32 colour)> layers,
                out string[] pieces,
                out Color32[] colours
            )
            {
                layers = new List<(string name, Color32 colour)> { ("air", new(128, 128, 128, 255)), ("skin", s_skin), ("shoes", s_other) };
                pieces = who switch
                {
                    "Woman_Nightie" => new[] { "bra", "brief", "nightie" },
                    "Woman_Churidar" or "Woman_Young" => new[] { "bra", "brief", "churidar", "kameez", "dupatta" },
                    _ => new[] { "bra", "brief", "pavada", "blouse", "saree" },
                };
                colours = new Color32[]
                {
                    new(242, 242, 242, 255),
                    new(13, 13, 13, 255),
                    new(230, 41, 41, 255),
                    new(61, 110, 230, 255),
                    new(250, 161, 41, 255),
                };
                for (int i = 0; i < pieces.Length; i++)
                {
                    layers.Add((pieces[i], colours[i]));
                }

                var table = new List<string>();
                foreach ((string name, Color32 c) in layers)
                {
                    table.Add($"\"{name}\": [{c.r}, {c.g}, {c.b}]");
                }

                File.WriteAllText(folder + "/layers.json", "{" + string.Join(", ", table) + "}");
            }
        }
    }
}
