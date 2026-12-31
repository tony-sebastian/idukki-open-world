using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using StringComparison = System.StringComparison;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Pictures of a person moving, frame by frame, on a plain floor: how the walk is judged without running the game.
    /// Writes Builds/Previews/person_[state]_[view].png, eight moments of the movement side by side.
    /// </summary>
    public static class CharacterPreview
    {
        // How far a bone is before his hips, in metres.
        static float Ahead(Animator of, HumanBodyBones bone) =>
            of.GetBoneTransform(bone).position.z - of.GetBoneTransform(HumanBodyBones.Hips).position.z;

        const int W = 240;
        const int H = 440;

        // How many moments of each clip the sheet of clips shows: IDUKKI_MOMENTS=30 lays one clip out finely, to find where a stroke repeats.
        static int Moments =>
            int.TryParse(System.Environment.GetEnvironmentVariable("IDUKKI_MOMENTS"), out int asked) && asked > 0 ? asked : 8;

        /// <summary>Builds the character's prefab again from his model and pictures, without importing the world: for work on the man himself.</summary>
        public static void Remake()
        {
            Idukki.Editor.Art.MaterialLibrary.Begin(WorldBuild.Gen);
            CharacterFactory.CreateHuman(WorldBuild.Gen, out _);
            AssetDatabase.SaveAssets();
            Debug.Log("IDUKKI_PREVIEW character made again");
        }

        public static void Strips()
        {
            Stage(out GameObject person, out Camera eye);
            var animator = person.GetComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; // outside play mode Unity otherwise leaves the limbs still
            Directory.CreateDirectory("Builds/Previews");
            foreach ((string name, float speed) in new[] { ("stand", 0f), ("walk", 1.45f), ("jog", 2.5f), ("run", 4f) })
            {
                foreach (
                    (string view, Vector3 from) in new[] { ("side", new Vector3(5f, 1.0f, 0f)), ("front", new Vector3(0.6f, 1.1f, 5f)) }
                )
                {
                    var sheet = new Texture2D(W * Moments, H, TextureFormat.RGB24, false);
                    var target = new RenderTexture(W, H, 24) { antiAliasing = 4 };
                    eye.targetTexture = target;
                    eye.aspect = W / (float)H;
                    animator.Rebind();
                    animator.SetFloat("Speed", speed);
                    animator.Update(0f);
                    animator.Update(0.5f);
                    float length = animator.GetCurrentAnimatorStateInfo(0).length;
                    for (int i = 0; i < Moments; i++)
                    {
                        animator.Update(length / Moments);
                        person.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                        GameObject frozen = Freeze(person);
                        eye.transform.position = from;
                        eye.transform.LookAt(new Vector3(0f, 0.86f, 0f));
                        eye.Render();
                        RenderTexture.active = target;
                        sheet.ReadPixels(new Rect(0, 0, W, H), i * W, 0);
                        Object.DestroyImmediate(frozen);
                    }
                    RenderTexture.active = null;
                    sheet.Apply();
                    File.WriteAllBytes($"Builds/Previews/person_{name}_{view}.png", sheet.EncodeToPNG());
                    Debug.Log($"IDUKKI_PERSON {name} {view} cycle {length:0.00} s");
                }
            }
        }

        /// <summary>Writes Builds/Previews/person_round.png: standing, seen from the front, the front quarter, the side, the back quarter and the back, for
        /// judging his build and stance.</summary>
        public static void Round()
        {
            Stage(out GameObject person, out Camera eye);
            var animator = person.GetComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Rebind();
            animator.Update(0f);
            animator.Update(1f);
            person.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Freeze(person);
            const int w = 420;
            const int h = 900;
            const int views = 5;
            var target = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            eye.targetTexture = target;
            eye.aspect = w / (float)h;
            eye.fieldOfView = 19f;
            var sheet = new Texture2D(w * views, h, TextureFormat.RGB24, false);
            Light sun = Object.FindAnyObjectByType<Light>();
            for (int i = 0; i < views; i++)
            {
                Quaternion round = Quaternion.Euler(0f, i * 45f, 0f);
                eye.transform.position = round * new Vector3(0f, 1f, 5.6f);
                eye.transform.LookAt(new Vector3(0f, 0.86f, 0f));
                sun.transform.rotation = Quaternion.Euler(40f, 180f + i * 45f + 35f, 0f);
                eye.Render();
                RenderTexture.active = target;
                sheet.ReadPixels(new Rect(0, 0, w, h), i * w, 0);
                RenderTexture.active = null;
            }
            sheet.Apply();
            File.WriteAllBytes("Builds/Previews/person_round.png", sheet.EncodeToPNG()); // And his face, close.
            const int f = 700;
            var close = new RenderTexture(f, f, 24) { antiAliasing = 4 };
            eye.targetTexture = close;
            eye.aspect = 1f;
            eye.fieldOfView = 12f;
            Vector3 face = animator.GetBoneTransform(HumanBodyBones.Head).position + Vector3.up * 0.07f;
            var portrait = new Texture2D(f * 3, f, TextureFormat.RGB24, false);
            for (int i = 0; i < 3; i++)
            {
                Quaternion round = Quaternion.Euler(0f, i * 40f, 0f);
                eye.transform.position = face + round * new Vector3(0f, 0f, 1.6f);
                eye.transform.LookAt(face);
                sun.transform.rotation = Quaternion.Euler(30f, 180f + i * 40f + 30f, 0f);
                eye.Render();
                RenderTexture.active = close;
                portrait.ReadPixels(new Rect(0, 0, f, f), i * f, 0);
                RenderTexture.active = null;
            }
            portrait.Apply();
            File.WriteAllBytes("Builds/Previews/person_face.png", portrait.EncodeToPNG());
            Debug.Log("IDUKKI_PERSON round");
        }

        /// <summary>Writes Builds/Previews/person_clips.png: every clip in the character's folder, one row each, eight moments from the side. Logs the
        /// order.</summary>
        public static void Clips()
        {
            Stage(out GameObject person, out Camera eye);
            const string folder = "Assets/_Project/Art/Characters/Human_A/Animations";
            const string licensed = "Assets/_Project/Art/Characters/Licensed/Animations";
            string[] files = Directory.GetFiles(folder, "*.fbx");
            System.Array.Sort(files);
            // IDUKKI_CLIPS=Swim,Tread shows only those; a licensed clip (docs/CHARACTERS.md) is shown in the row under our own of the same name.
            string only = System.Environment.GetEnvironmentVariable("IDUKKI_CLIPS");
            if (Directory.Exists(licensed))
            {
                files = files
                    .Concat(Directory.GetFiles(licensed, "*.fbx"))
                    .OrderBy(f => Path.GetFileName(f) + (f.Contains("/Licensed/") ? "~" : ""))
                    .ToArray();
            }

            if (!string.IsNullOrEmpty(only))
            {
                files = files
                    .Where(f => File.Exists(f))
                    .Where(f => only.Split(',').Contains(Path.GetFileNameWithoutExtension(f).Substring("ANIM_Human_".Length)))
                    .ToArray();
            }

            const int w = 200;
            const int h = 200;
            var target = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            eye.targetTexture = target;
            eye.aspect = 1f;
            eye.fieldOfView = 28f;
            var sheet = new Texture2D(w * Moments, h * files.Length, TextureFormat.RGB24, false);
            string order = "";
            string trace = "";
            // IDUKKI_FOLDED=1: with the mundu folded up, as he always has it when he does more than walk.
            if (System.Environment.GetEnvironmentVariable("IDUKKI_FOLDED") == "1")
            {
                person.GetComponent<Idukki.People.Mundu>().Wear(true);
            }

            eye.Render();
            var animator = person.GetComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.applyRootMotion = false;
            for (int f = 0; f < files.Length; f++)
            {
                AnimationClip clip = null;
                foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(files[f].Replace('\\', '/')))
                {
                    if (o is AnimationClip c && !c.name.StartsWith("__", StringComparison.Ordinal))
                    {
                        clip = c;
                    }
                }
                // In the water his feet hang this far under the surface (Rules/Water/Swimming): a line there shows whether his head is out.
                float surface = clip.name == "Tread" ? Idukki.Rules.Water.Swimming.FloatUpright
                    : clip.name.StartsWith("Swim", StringComparison.Ordinal) ? Idukki.Rules.Water.Swimming.FloatFlat
                    : 0f,
                    lowest = 9f,
                    highest = 0f;
                GameObject water = null;
                if (surface > 0f)
                {
                    water = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    water.transform.position = new Vector3(-1.2f, surface, 0f);
                    water.transform.localScale = new Vector3(0.02f, 0.012f, 6f);
                }
                Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
                for (int i = 0; i < Moments; i++)
                {
                    // Played as the game plays it: through his animator, on the spot (the game moves him, not the clip), so a clip's lift and its
                    // place over his feet are seen as they will be.
                    var graph = UnityEngine.Playables.PlayableGraph.Create("clip");
                    graph.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.Manual);
                    var playing = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip);
                    UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "out", animator).SetSourcePlayable(playing);
                    playing.SetTime(clip.length * (i + 0.5f) / Moments);
                    graph.Evaluate(0f);
                    person.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    GameObject frozen = Freeze(person);
                    lowest = Mathf.Min(lowest, head.position.y);
                    highest = Mathf.Max(highest, head.position.y);
                    graph.Destroy();
                    if (Moments > 8)
                    {
                        trace +=
                            $"{clip.length * (i + 0.5f) / Moments:0.00}s head {head.position.y:0.00} hand "
                            + $"{Ahead(animator, HumanBodyBones.RightHand):0.00} foot {Ahead(animator, HumanBodyBones.RightFoot):0.00} | ";
                    }

                    eye.transform.position = new Vector3(4.6f, 1.1f, 0.6f);
                    eye.transform.LookAt(new Vector3(0f, 0.85f, 0f));
                    eye.Render();
                    RenderTexture.active = target;
                    sheet.ReadPixels(new Rect(0, 0, w, h), i * w, (files.Length - 1 - f) * h);
                    RenderTexture.active = null;
                    Object.DestroyImmediate(frozen);
                }
                if (water)
                {
                    Object.DestroyImmediate(water);
                }

                order +=
                    $"{f + 1} {clip.name}{(files[f].Contains("/Licensed/") ? " (licensed)" : "")} {clip.length:0.00}s head "
                    + $"{lowest:0.00}-{highest:0.00} m{(surface > 0f ? $" water {surface:0.00}" : "")}; ";
            }
            if (trace.Length > 0)
            {
                Debug.Log("IDUKKI_PERSON trace " + trace);
            }

            sheet.Apply();
            Directory.CreateDirectory("Builds/Previews");
            File.WriteAllBytes("Builds/Previews/person_clips.png", sheet.EncodeToPNG());
            Debug.Log("IDUKKI_PERSON clips " + order);
        }

        /// <summary>
        /// Writes Builds/Previews/people_men.png: the men of the village who stand on the library's body (PeopleFactory), each from
        /// the front (upper row) and from behind (lower row), in the order logged. 40 s; look at it after any change to them.
        /// </summary>
        public static void Men() => Row(PeopleFactory.LibraryMenNames.ToArray(), "men");

        /// <summary>Writes Builds/Previews/people_women.png: the same for the women on the library's body.</summary>
        public static void Women() => Row(PeopleFactory.LibraryWomenNames.ToArray(), "women");

        static void Row(string[] names, string file)
        {
            Stage(out GameObject player, out Camera eye);
            Idukki.Editor.Art.MaterialLibrary.Begin(WorldBuild.Gen);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Generated/Characters/PF_Character_Human_A.prefab");
            Object.DestroyImmediate(player);
            const int w = 300;
            const int h = 660;
            var target = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            eye.targetTexture = target;
            eye.aspect = w / (float)h;
            eye.fieldOfView = 19f;
            var sheet = new Texture2D(w * names.Length, h * 2, TextureFormat.RGB24, false);
            Light sun = Object.FindAnyObjectByType<Light>();
            for (int i = 0; i < names.Length; i++)
            {
                GameObject one = PeopleFactory.SomebodyForALook(WorldBuild.Gen, prefab, names[i]);
                one.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var animator = one.GetComponent<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.Rebind();
                animator.Update(0f);
                animator.Update(1f);
                if (i == 0)
                {
                    eye.Render(); // the first picture of a new scene is drawn before its light is ready
                }

                for (int side = 0; side < 2; side++)
                {
                    Quaternion round = Quaternion.Euler(0f, side * 180f + 12f, 0f);
                    eye.transform.position = round * new Vector3(0f, 1f, 6.2f);
                    eye.transform.LookAt(new Vector3(0f, 0.88f, 0f));
                    sun.transform.rotation = Quaternion.Euler(40f, 180f + side * 180f + 40f, 0f);
                    eye.Render();
                    RenderTexture.active = target;
                    sheet.ReadPixels(new Rect(0, 0, w, h), i * w, (1 - side) * h);
                    RenderTexture.active = null;
                }
                Object.DestroyImmediate(one);
            }
            sheet.Apply();
            Directory.CreateDirectory("Builds/Previews");
            File.WriteAllBytes($"Builds/Previews/people_{file}.png", sheet.EncodeToPNG());
            AssetDatabase.SaveAssets();
            Debug.Log($"IDUKKI_PERSON {file} " + string.Join(", ", names));
        }

        internal static void Stage(out GameObject person, out Camera eye)
        {
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Generated/Characters/PF_Character_Human_A.prefab");
            person = (GameObject)Object.Instantiate(prefab);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.6f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(45f, 145f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.62f);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.transform.localScale = Vector3.one * 20f;
            eye = new GameObject("Eye").AddComponent<Camera>();
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = new Color(0.62f, 0.68f, 0.74f);
            eye.fieldOfView = 24f;
        }

        /// <summary>Writes Builds/Previews/person_folding.png and person_letdown.png: the mundu folded up and let down by hand, from the front and from
        /// behind.</summary>
        public static void Folding()
        {
            bool close = System.Environment.GetEnvironmentVariable("IDUKKI_CLOSE") == "1"; // his waist and hands only: that is where the faults are
            bool shirt = System.Environment.GetEnvironmentVariable("IDUKKI_SHIRT") == "1"; // over his shirt, or over his skin
            foreach (bool up in new[] { true, false })
            {
                Stage(out GameObject person, out Camera eye);
                var animator = person.GetComponent<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.Rebind();
                animator.Update(0f);
                animator.Update(1f);
                person.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var worn = person.GetComponent<Idukki.People.Mundu>();
                worn.Have(true, shirt);
                worn.Wear(!up);
                worn.BeginToFold(up);
                var movement = person.GetComponent<Idukki.People.MunduMovement>();
                var target = new RenderTexture(W, H, 24) { antiAliasing = 4 };
                eye.targetTexture = target;
                eye.aspect = W / (float)H;
                var sheet = new Texture2D(W * Moments, H * 2, TextureFormat.RGB24, false);
                eye.Render(); // (the first picture of a new scene comes out without its light)
                for (int i = 0; i < Moments; i++)
                {
                    float part = 0.999f * i / (Moments - 1f);
                    if (i > 0)
                    {
                        worn.Pass(
                            0.999f / (Moments - 1f) * (up ? Idukki.Rules.Dress.Folding.UpSeconds : Idukki.Rules.Dress.Folding.DownSeconds)
                        );
                    }

                    movement.ShowAt(up, shirt, part);
                    GameObject frozen = Freeze(person);
                    Transform cloth = person.transform.Find("MunduMoving");
                    foreach (int view in new[] { 0, 1 })
                    {
                        eye.transform.position =
                            Quaternion.Euler(0f, view * 180f, 0f) * (close ? new Vector3(0.25f, 1.05f, 2.3f) : new Vector3(0.6f, 1.1f, 5f));
                        eye.transform.LookAt(new Vector3(0f, close ? 0.90f : 0.86f, 0f));
                        eye.Render();
                        RenderTexture.active = target;
                        sheet.ReadPixels(new Rect(0, 0, W, H), i * W, (1 - view) * H);
                    }
                    if (!cloth)
                    {
                        throw new System.InvalidOperationException("No moving cloth on him.");
                    }

                    Object.DestroyImmediate(frozen);
                }
                RenderTexture.active = null;
                sheet.Apply();
                Directory.CreateDirectory("Builds/Previews");
                File.WriteAllBytes($"Builds/Previews/person_{(up ? "folding" : "letdown")}.png", sheet.EncodeToPNG());
            }
            Debug.Log("IDUKKI_PERSON folding");
        }

        /// <summary>Writes Builds/Previews/film/0000.jpg...: standing, walking, jogging and running past the camera at the speed the feet move, 30 frames a
        /// second.</summary>
        public static void Film()
        {
            Stage(out GameObject person, out Camera eye);
            var animator = person.GetComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Rebind();
            const int w = 960;
            const int h = 540;
            var target = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            eye.targetTexture = target;
            eye.aspect = w / (float)h;
            eye.fieldOfView = 25f;
            var frame = new Texture2D(w, h, TextureFormat.RGB24, false);
            for (int i = -30; i <= 60; i++)
            {
                var line = GameObject.CreatePrimitive(PrimitiveType.Cube);
                line.transform.position = new Vector3(0f, 0f, i);
                line.transform.localScale = new Vector3(6f, 0.02f, 0.05f);
            } // a line every metre shows any sliding
            string folder = "Builds/Previews/film";
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }

            Directory.CreateDirectory(folder);
            float z = 0f;
            float speed = 0f;
            int n = 0;
            foreach ((float seconds, float wanted) in new[] { (2.5f, 0f), (4.5f, 1.45f), (3f, 2.7f), (3.5f, 4f), (1.5f, 0f) })
            {
                for (float t = 0f; t < seconds; t += 1f / 30f)
                {
                    speed = Mathf.MoveTowards(speed, wanted, 7f / 30f);
                    animator.SetFloat("Speed", speed, 0.1f, 1f / 30f);
                    float shown = animator.GetFloat("Speed");
                    animator.speed = Mathf.Max(1f, shown / 3.5f);
                    animator.Update(1f / 30f);
                    z += speed / 30f;
                    person.transform.SetPositionAndRotation(new Vector3(0f, 0f, z), Quaternion.identity);
                    GameObject frozen = Freeze(person);
                    eye.transform.position = new Vector3(3.9f, 1.25f, z + 1.9f);
                    eye.transform.LookAt(new Vector3(0f, 0.86f, z));
                    eye.Render();
                    RenderTexture.active = target;
                    frame.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                    RenderTexture.active = null;
                    File.WriteAllBytes($"{folder}/{n++:0000}.jpg", frame.EncodeToJPG(92));
                    Object.DestroyImmediate(frozen);
                }
            }

            Debug.Log($"IDUKKI_PERSON film {n} frames");
        }

        // The skin is worked out once per drawn frame, and all these pictures are taken within one, so each pose is baked into plain meshes.
        internal static GameObject Freeze(GameObject person)
        {
            var frozen = new GameObject("Frozen");
            foreach (SkinnedMeshRenderer skin in person.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                skin.enabled = false;
                var mesh = new Mesh();
                skin.BakeMesh(mesh, true);
                var part = new GameObject(skin.name);
                part.transform.SetParent(frozen.transform);
                part.transform.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
                part.transform.localScale = skin.transform.lossyScale;
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                part.AddComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
            }
            return frozen;
        }
    }
}
