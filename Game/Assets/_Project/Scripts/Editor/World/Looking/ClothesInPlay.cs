using System;
using System.IO;
using System.Linq;
using System.Text;
using Idukki.People;
using OpenWorld.People;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// The layers test in the running game (P-0070): he walks and runs with his clothes moving as cloth and his body bent as a phone bends it, every layer in a
    /// flat colour,
    /// seen from behind, from the side and from in front. The test that runs with the game stopped sees none of that. It counts, for each way of drawing him,
    /// the places where
    /// skin comes through the mundu and the mundu through the shirt, and writes pictures: Builds/Previews/clothes_(way)_(what he does).png. Start:
    /// ClothesInPlay.Begin.
    /// </summary>
    public static class ClothesInPlay
    {
        const string Asked = "-idukki-clothes";
        const string AsHeIs = "-idukki-as-he-is"; // his real clothes, to be looked at; nothing is counted
        const int Wide = 400;
        const int High = 810; // what High draws on a phone with a screen of 1080
        const int Sides = 3;
        const int Settles = 45;
        const int Moments = 24;
        const int Kept = 8;
        const float Frame = 1f / 30f;

        static readonly Color32 s_skin = new Color32(130, 90, 60, 255);
        static readonly Color32 s_boxer = new Color32(0, 0, 0, 255);
        static readonly Color32 s_mundu = new Color32(230, 40, 40, 255);
        static readonly Color32 s_shirt = new Color32(60, 110, 230, 255);

        static readonly (string name, int bones, float shapeError, bool cloth)[] s_ways =
        {
            ("computer", 4, 1f, true),
            ("phone", 2, 3f, true),
        };

        static readonly (string name, bool folded, float speed)[] s_does =
        {
            ("down_stands", false, 0f),
            ("down_walks", false, 1.45f),
            ("down_jogs", false, 2.7f),
            ("up_walks", true, 1.45f),
            ("up_runs", true, 4f),
        };

        static GameObject s_person;
        static Animator s_animator;
        static Camera s_eye;
        static RenderTexture s_target;
        static Texture2D s_all;
        static Texture2D s_one;
        static int s_way;
        static int s_doing;
        static int s_frame;
        static int s_through;
        static int s_shirtThrough;
        static int s_worst;

        public static void Begin()
        {
            CharacterPreview.Stage(out GameObject person, out Camera _);
            person.name = "Him";
            if (!person.GetComponent<ClothInWind>())
            {
                ClothFactory.Dress(person);
            }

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

            if (!s_person)
            {
                MakeReady();
            }

            if (s_frame == 0)
            {
                Start();
            }

            Walk();
            s_frame++;
            if (s_frame > Settles)
            {
                Look(s_frame - Settles - 1);
            }

            if (s_frame < Settles + Moments)
            {
                return;
            }

            Finish();
            s_frame = 0;
            s_doing++;
            if (s_doing < s_does.Length)
            {
                return;
            }

            s_doing = 0;
            s_way++;
            if (s_way < s_ways.Length)
            {
                return;
            }

            EditorApplication.update -= Step;
            Debug.Log("IDUKKI_CLOTHES done");
        }

        static void MakeReady()
        {
            Time.captureDeltaTime = Frame;
            s_person = GameObject.Find("Him");
            s_animator = s_person.GetComponent<Animator>();
            s_animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            s_animator.applyRootMotion = false;
            s_eye = Camera.main ? Camera.main : UnityEngine.Object.FindAnyObjectByType<Camera>();
            s_eye.clearFlags = CameraClearFlags.SolidColor;
            s_eye.backgroundColor = new Color32(200, 205, 210, 255);
            s_eye.fieldOfView = 30f;
            s_eye.allowMSAA = false;
            s_target = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 1 };
            s_one = new Texture2D(Wide, High, TextureFormat.RGB24, false);
            foreach (SkinnedMeshRenderer part in s_person.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                part.updateWhenOffscreen = true;
                if (!Real)
                {
                    part.sharedMaterials = part.sharedMaterials.Select(_ => LayersPreview.Flat(ColourOf(part.name), 0f)).ToArray();
                }
            }
        }

        static bool Real => Array.IndexOf(Environment.GetCommandLineArgs(), AsHeIs) >= 0;

        static Color32 ColourOf(string part)
        {
            if (part.StartsWith("Mundu", StringComparison.Ordinal))
            {
                return s_mundu;
            }

            if (part.StartsWith("Clothes", StringComparison.Ordinal))
            {
                return s_shirt;
            }

            return part.StartsWith("Boxer", StringComparison.Ordinal) ? s_boxer : s_skin;
        }

        static void Start()
        {
            (string _, int bones, float shapeError, bool cloth) = s_ways[s_way];
            QualitySettings.skinWeights = bones == 2 ? SkinWeights.TwoBones : SkinWeights.FourBones;
            QualitySettings.meshLodThreshold = shapeError;
            QualitySettings.lodBias = 1f;
            foreach (Cloth c in s_person.GetComponentsInChildren<Cloth>(true))
            {
                c.enabled = cloth;
            }

            var worn = s_person.GetComponent<Mundu>();
            worn.Have(true, true);
            worn.Wear(s_does[s_doing].folded);
            s_all = new Texture2D(Wide * Kept, High * Sides, TextureFormat.RGB24, false);
            s_through = 0;
            s_shirtThrough = 0;
            s_worst = 0;
        }

        static void Walk()
        {
            float speed = s_does[s_doing].speed;
            s_animator.SetFloat("Speed", speed);
            s_person.transform.position += s_person.transform.forward * (speed * Frame);
        }

        static void Look(int moment)
        {
            for (int side = 0; side < Sides; side++)
            {
                Vector3 middle = s_person.transform.position + Vector3.up * 0.92f;
                s_eye.transform.position =
                    middle + s_person.transform.rotation * Quaternion.Euler(0f, 180f - side * 90f, 0f) * new Vector3(0f, 0.25f, 3.9f);
                s_eye.transform.LookAt(middle);
                Color32[] whole = Photograph(true, true, true);
                if (moment % (Moments / Kept) == 0)
                {
                    s_all.SetPixels32(moment / (Moments / Kept) * Wide, (Sides - 1 - side) * High, Wide, High, whole);
                }

                if (Real)
                {
                    continue;
                }

                Count(whole, Photograph(false, true, true), Photograph(false, false, true));
            }
        }

        // Where only his clothes are drawn and the mundu is seen, below his hands, there skin has come through; and where only the shirt is drawn and is seen,
        // no mundu.
        static void Count(Color32[] whole, Color32[] clothes, Color32[] shirt)
        {
            int through = 0;
            int hands = Mathf.RoundToInt(High * 0.36f);
            for (int i = 0; i < whole.Length; i++)
            {
                bool below = i / Wide < hands;
                if (below && Is(clothes[i], s_mundu) && (Is(whole[i], s_skin) || Is(whole[i], s_boxer)))
                {
                    through++;
                }

                if (Is(shirt[i], s_shirt) && Is(whole[i], s_mundu))
                {
                    s_shirtThrough++;
                }
            }

            s_through += through;
            s_worst = Mathf.Max(s_worst, through);
        }

        static bool Is(Color32 seen, Color32 colour) =>
            Mathf.Abs(seen.r - colour.r) + Mathf.Abs(seen.g - colour.g) + Mathf.Abs(seen.b - colour.b) < 40;

        static Color32[] Photograph(bool body, bool mundu, bool shirt)
        {
            foreach (SkinnedMeshRenderer part in s_person.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                Color32 colour = ColourOf(part.name);
                part.forceRenderingOff =
                    Is(colour, s_mundu) ? !mundu
                    : Is(colour, s_shirt) ? !shirt
                    : !body;
            }

            s_eye.targetTexture = s_target;
            s_eye.Render();
            RenderTexture.active = s_target;
            s_one.ReadPixels(new Rect(0, 0, Wide, High), 0, 0);
            RenderTexture.active = null;
            s_eye.targetTexture = null;
            foreach (SkinnedMeshRenderer part in s_person.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                part.forceRenderingOff = false;
            }

            return s_one.GetPixels32();
        }

        static void Finish()
        {
            string way = s_ways[s_way].name;
            string does = s_does[s_doing].name;
            s_all.Apply();
            Directory.CreateDirectory("Builds/Previews");
            File.WriteAllBytes($"Builds/Previews/{(Real ? "worn" : "clothes")}_{way}_{does}.png", s_all.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(s_all);
            var line = new StringBuilder("IDUKKI_CLOTHES ").Append(way).Append(' ').Append(does);
            line.Append(
                $": skin through the mundu {s_through / (Moments * Sides)} px a picture, worst {s_worst}; mundu through the shirt "
                    + $"{s_shirtThrough / (Moments * Sides)}"
            );
            Debug.Log(line);
        }
    }
}
