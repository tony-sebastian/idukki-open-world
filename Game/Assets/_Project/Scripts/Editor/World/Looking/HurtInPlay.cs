using System;
using System.IO;
using System.Linq;
using OpenWorld.People;
using OpenWorld.Rules.People;
using UnityEditor;
using UnityEngine;
using BodyPart = OpenWorld.Rules.People.BodyPart;

namespace Idukki.Editor.World
{
    /// <summary>
    /// How somebody takes it, in the running game: struck at one place after another, from every side, by a blade, a fist and a vehicle, one row of pictures
    /// each:
    /// Builds/Previews/hurt_(number).png. Start: HurtInPlay.Begin with the option -idukki-hurt.
    /// </summary>
    public static class HurtInPlay
    {
        const string Asked = "-idukki-hurt";
        const int Size = 240;
        const int RowsASheet = 6;
        const float Frame = 1f / 30f;

        static readonly float[] s_short = { 0.03f, 0.13f, 0.27f, 0.4f, 0.6f, 0.8f, 1.1f, 1.4f, 1.8f, 2.3f, 3f, 4f };
        static readonly float[] s_down =
        {
            0.07f,
            0.3f,
            0.6f,
            0.9f,
            1.3f,
            2f,
            10.9f,
            11.1f,
            11.25f,
            11.6f,
            12.5f,
            13.6f,
            14.6f,
            15.5f,
            16.2f,
            17f,
        };

        static readonly (string name, float from, bool down, Action<Person, Vector3> does)[] s_cases =
        {
            ("fist, head, front", 0f, false, (p, from) => p.Beaten(from, BodyPart.Head, 20f)),
            ("fist, head, left", -90f, false, (p, from) => p.Beaten(from, BodyPart.Head, 20f)),
            ("fist, head, right", 90f, false, (p, from) => p.Beaten(from, BodyPart.Head, 20f)),
            ("fist, belly", 0f, false, (p, from) => p.Beaten(from, BodyPart.Belly, 20f)),
            ("fist, back", 180f, false, (p, from) => p.Beaten(from, BodyPart.Chest, 20f)),
            ("blade, chest", 0f, false, (p, from) => Cut(p, from, BodyPart.Chest)),
            ("blade, belly", 0f, false, (p, from) => Cut(p, from, BodyPart.Belly)),
            ("blade, arm, right", 90f, false, (p, from) => Cut(p, from, BodyPart.Arm)),
            ("blade, leg", 0f, true, (p, from) => Cut(p, from, BodyPart.Leg)),
            ("knocked out from the front", 0f, true, (p, from) => p.Beaten(from, BodyPart.Head, 90f)),
            ("knocked out from behind", 180f, true, (p, from) => p.Beaten(from, BodyPart.Head, 90f)),
            ("vehicle from the front", 0f, true, (p, from) => Meet(p, from, 6f)),
            ("vehicle from the left", -90f, true, (p, from) => Meet(p, from, 6f)),
            ("vehicle from behind", 180f, true, (p, from) => Meet(p, from, 6f)),
            ("vehicle, slow, from the front", 0f, true, (p, from) => Meet(p, from, 3.5f)),
            ("vehicle, fast, from the front", 0f, false, (p, from) => Meet(p, from, 15f)),
            ("vehicle, fast, from the right", 90f, false, (p, from) => Meet(p, from, 15f)),
            ("blade, chest, twice", 0f, false, (p, from) => Twice(p, from, BodyPart.Chest)),
            ("blade, belly, twice", 0f, false, (p, from) => Twice(p, from, BodyPart.Belly)),
            ("blade, back, twice", 180f, false, (p, from) => Twice(p, from, BodyPart.Chest)),
        };

        static GameObject s_pattern;
        static Person s_he;
        static Camera s_eye;
        static RenderTexture s_target;
        static Texture2D s_sheet;
        static int s_case;
        static int s_shot;
        static float s_time;

        public static void Begin()
        {
            CharacterPreview.Stage(out GameObject person, out Camera _);
            person.name = "Pattern";
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        static void Boot()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), Asked) >= 0)
            {
                EditorApplication.update += Step;
            }
        }

        static void Step()
        {
            if (!EditorApplication.isPlaying || Time.frameCount < 3)
            {
                return;
            }

            if (!s_pattern)
            {
                MakeReady();
            }

            if (!s_he)
            {
                Begin(s_case);
                return;
            }

            (string name, float side, bool down, Action<Person, Vector3> does) = s_cases[s_case];
            float[] times = down ? s_down : s_short;
            if (s_time < 0f && s_time + Frame >= 0f)
            {
                does(s_he, Quaternion.Euler(0f, side, 0f) * Vector3.forward * 1.2f);
            }

            s_time += Frame;
            if (s_time < times[s_shot])
            {
                return;
            }

            Photograph(s_shot, s_case % RowsASheet);
            s_shot++;
            if (s_shot < times.Length)
            {
                return;
            }

            Debug.Log($"IDUKKI_HURT {s_case + 1} {name}: dead {s_he.Dead}, down {s_he.Down}, at {s_he.transform.position}");
            UnityEngine.Object.Destroy(s_he.gameObject);
            s_he = null;
            s_case++;
            if (s_case % RowsASheet == 0 || s_case == s_cases.Length)
            {
                Save();
            }

            if (s_case < s_cases.Length)
            {
                return;
            }

            EditorApplication.update -= Step;
            Debug.Log("IDUKKI_HURT done");
        }

        static void MakeReady()
        {
            Time.captureDeltaTime = Frame;
            s_pattern = GameObject.Find("Pattern");
            s_pattern.SetActive(false);
            if (!s_pattern.GetComponent<Collider>())
            {
                s_pattern.AddComponent<CapsuleCollider>().height = 1.7f;
            }

            if (!s_pattern.GetComponent<Person>())
            {
                s_pattern.AddComponent<Person>().Configure(Person.Role.Bystander, 0, false, Vector3.zero, 1.39f);
            }

            foreach (MonoBehaviour part in s_pattern.GetComponents<MonoBehaviour>().Where(m => m is Idukki.Player.PlayerBody))
            {
                UnityEngine.Object.DestroyImmediate(part);
            }

            s_eye = Camera.main ? Camera.main : UnityEngine.Object.FindAnyObjectByType<Camera>();
            s_eye.tag = "MainCamera";
            s_eye.fieldOfView = 34f;
            s_target = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        }

        static void Begin(int number)
        {
            if (number % RowsASheet == 0)
            {
                s_sheet = new Texture2D(Size * s_down.Length, Size * RowsASheet, TextureFormat.RGB24, false);
            }

            GameObject go = UnityEngine.Object.Instantiate(s_pattern, Vector3.zero, Quaternion.identity);
            go.SetActive(true);
            s_he = go.GetComponent<Person>();
            go.GetComponent<Animator>().applyRootMotion = false;
            foreach (SkinnedMeshRenderer part in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                part.updateWhenOffscreen = true;
            }

            s_eye.transform.position = new Vector3(4.2f, 1.6f, 1.4f);
            s_time = -0.7f;
            s_shot = 0;
        }

        static void Photograph(int column, int row)
        {
            Vector3 middle = s_he.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Hips).position;
            middle.y = 0.75f;
            s_eye.transform.position = middle + new Vector3(4.2f, 0.9f, 1.4f);
            s_eye.transform.LookAt(middle);
            s_eye.targetTexture = s_target;
            s_eye.Render();
            RenderTexture.active = s_target;
            s_sheet.ReadPixels(new Rect(0, 0, Size, Size), column * Size, (RowsASheet - 1 - row) * Size);
            RenderTexture.active = null;
            s_eye.targetTexture = null;
        }

        static void Save()
        {
            s_sheet.Apply();
            Directory.CreateDirectory("Builds/Previews");
            File.WriteAllBytes($"Builds/Previews/hurt_{(s_case - 1) / RowsASheet + 1}.png", s_sheet.EncodeToPNG());
        }

        static void Cut(Person he, Vector3 from, BodyPart part)
        {
            Vector3 way = -from.normalized;
            he.Struck(
                new Wound
                {
                    Part = part,
                    At = new System.Numerics.Vector3(0f, 1.1f, 0f),
                    Way = new System.Numerics.Vector3(way.x, 0f, way.z),
                    Speed = 13f,
                    From = new System.Numerics.Vector3(from.x, 0f, from.z),
                }
            );
        }

        static void Twice(Person he, Vector3 from, BodyPart part)
        {
            Cut(he, from, part);
            Cut(he, from, part);
        }

        static void Meet(Person he, Vector3 from, float speed) => he.RunInto(-from.normalized * speed, speed, BodyPart.Leg);
    }
}
