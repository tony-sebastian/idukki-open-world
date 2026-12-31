using System.IO;
using Idukki.Combat;
using Idukki.Core;
using Idukki.Rules.Combat;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// A film of the urumi without running the game: rest, the three strokes, the whirl, rest again. Batch: -executeMethod
    /// Idukki.Editor.World.UrumiPreview.Film
    /// Output: Game/Builds/Previews/urumi/0000.jpg..., 30 pictures a second, the physics at 60.
    /// </summary>
    public static class UrumiPreview
    {
        public static void Film()
        {
            CharacterPreview.Stage(out GameObject person, out Camera eye);
            Object.DestroyImmediate(GameObject.Find("Plane"));
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.transform.localScale = Vector3.one * 5f;
            Material ground = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            ground.SetTexture(
                "_BaseMap",
                AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/ThirdParty/PolyHaven/Laterite/T_Laterite_Albedo.jpg")
            );
            ground.mainTextureScale = Vector2.one * 16f;
            ground.SetFloat("_Smoothness", 0.1f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = ground;
            var animator = person.GetComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Rebind();
            animator.Update(0f);
            animator.Update(0.4f);
            person.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Material steel = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Generated/Materials/M_Urumi_Steel.mat");
            Material sheen = VehicleEffects.Sheen();
            var rig = new UrumiRig(animator, person.transform);
            var blade = new SteelRibbon();
            var look = new BladeLook(steel, sheen);
            const int w = 960;
            const int h = 720;
            var target = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            eye.targetTexture = target;
            eye.aspect = w / (float)h;
            eye.fieldOfView = 38f;
            var frame = new Texture2D(w, h, TextureFormat.RGB24, false);
            string folder = "Builds/Previews/urumi";
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }

            Directory.CreateDirectory(folder);
            var steps = new System.Collections.Generic.List<(int what, float seconds)>
            {
                (-1, 0.9f),
                (0, UrumiForm.Lasts[0]),
                (1, UrumiForm.Lasts[1]),
                (2, UrumiForm.Lasts[2]),
                (-1, 1.6f),
                (3, 3.2f),
                (-1, 1.4f),
            };
            float now = 0f;
            float much = 0f;
            int n = 0;
            int shot = 0;
            bool begun = false;
            UrumiPose last = UrumiForm.Stroke(0, 0f);
            string log = "";
            bool guard = false;
            float worst = 0f;
            foreach ((int what, float seconds) in steps)
            {
                UrumiPose from = last;
                float top = 0f;
                float far = 0f;
                if (what >= 0 != guard)
                {
                    guard = what >= 0;
                    animator.CrossFadeInFixedTime(guard ? "Guard" : "Locomotion", guard ? 0.12f : 0.4f, 0);
                }
                for (float t = 0f; t < seconds; t += 1f / 60f)
                {
                    const float dt = 1f / 60f;
                    now += dt;
                    animator.Update(dt);
                    UrumiPose p =
                        what < 0 ? last
                        : what == 3 ? UrumiForm.Whirl(t * UrumiForm.Best.Rate)
                        : UrumiForm.Stroke(what, t);
                    if (what >= 0)
                    {
                        p = UrumiPose.Blend(from, p, Mathf.SmoothStep(0f, 1f, t / 0.12f));
                    }
                    else
                    {
                        p.Turn = 0f;
                        p.Lift = 0f;
                    }
                    last = p;
                    much = Mathf.MoveTowards(much, what >= 0 ? 1f : 0f, dt / (what >= 0 ? 0.10f : 0.45f));
                    person.transform.SetPositionAndRotation(Vector3.up * p.Lift, Quaternion.Euler(0f, p.Turn, 0f));
                    BladeGrip grip = rig.Pose(p, Mathf.SmoothStep(0f, 1f, much), dt);
                    if (!begun)
                    {
                        rig.Own(blade.Posts);
                        blade.Begin(grip);
                        begun = true;
                    }
                    blade.Posts.Clear();
                    rig.Own(blade.Posts);
                    blade.Move(grip, dt, before => look.Remember(blade, now, before));
                    top = Mathf.Max(top, blade.TipSpeed);
                    far = Mathf.Max(far, Vector3.Distance(blade.At[SteelRibbon.Nodes - 1].ToEngine(), person.transform.position));
                    float length = 0f;
                    for (int i = 1; i < SteelRibbon.Nodes; i++)
                    {
                        length += (blade.At[i] - blade.At[i - 1]).Length();
                    }

                    worst = Mathf.Max(worst, Mathf.Abs(length - SteelRibbon.Length));
                    if (shot++ % 2 == 1)
                    {
                        continue;
                    }

                    GameObject frozen = CharacterPreview.Freeze(person);
                    eye.transform.position = new Vector3(2.4f, 1.75f, 4.3f);
                    eye.transform.LookAt(new Vector3(0f, 1.05f, 0.2f));
                    look.Draw(blade, eye.transform.position, new Color(0.95f, 0.97f, 1f));
                    eye.Render();
                    RenderTexture.active = target;
                    frame.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                    RenderTexture.active = null;
                    File.WriteAllBytes($"{folder}/{n++:0000}.jpg", frame.EncodeToJPG(90));
                    Object.DestroyImmediate(frozen);
                }
                log += $" [{what}: tip {top:0.0} m/s, out to {far:0.00} m]";
            }
            Debug.Log($"IDUKKI_URUMI {n} pictures, stretched at most {worst * 1000f:0.0} mm;{log}");
        }

        /// <summary>Tries many ways of whirling and logs the best: the blade held open (tip far from the hand), off his body, and fast. No pictures.</summary>
        public static void Search()
        {
            CharacterPreview.Stage(out GameObject person, out Camera _);
            var animator = person.GetComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Rebind();
            animator.Update(0f);
            animator.CrossFadeInFixedTime("Guard", 0f, 0);
            animator.Update(0.5f);
            var rig = new UrumiRig(animator, person.transform);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var rnd = new System.Random(7);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)rnd.NextDouble());
            var all = new System.Collections.Generic.List<(float score, string say, UrumiWheels w)>();
            (float, string) Try(UrumiWheels w)
            {
                var blade = new SteelRibbon();
                bool begun = false;
                float open = 0f;
                float speed = 0f;
                float least = 9f;
                int n = 0;
                int touch = 0;
                const float dt = 1f / 60f;
                for (float t = 0f; t < 4f; t += dt)
                {
                    animator.Update(0f);
                    animator.Play("Guard", 0, 0.3f);
                    animator.Update(0f);
                    person.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    BladeGrip g = rig.Pose(UrumiForm.Whirl(t * w.Rate, w), 1f, dt);
                    blade.Posts.Clear();
                    rig.Own(blade.Posts);
                    if (!begun)
                    {
                        blade.Begin(g);
                        begun = true;
                    }
                    blade.Move(g, dt);
                    if (t < 1.2f)
                    {
                        continue;
                    }

                    float o = (blade.At[SteelRibbon.Nodes - 1] - blade.At[0]).Length() / SteelRibbon.Length;
                    open += o;
                    least = Mathf.Min(least, o);
                    speed += blade.TipSpeed;
                    n++;
                    foreach (BladePost p in blade.Posts)
                    {
                        for (int i = 4; i < SteelRibbon.Nodes; i++)
                        {
                            Vector3 ab = (p.B - p.A).ToEngine();
                            Vector3 off = (blade.At[i] - p.A).ToEngine();
                            if ((off - ab * Mathf.Clamp01(Vector3.Dot(off, ab) / ab.sqrMagnitude)).magnitude < p.Radius + 0.004f)
                            {
                                touch++;
                                i = 99;
                            }
                        }
                    }
                }
                float share = touch / (float)n;
                return (
                    open / n + least * 0.4f - share * 0.8f + Mathf.Min(1f, speed / n / 16f) * 0.25f,
                    $"open {open / n:0.00} least {least:0.00} touching {share:0.00} tip {speed / n:0} m/s"
                );
            }
            void Keep(UrumiWheels w)
            {
                var (score, say) = Try(w);
                all.Add((score, say, w));
            }
            while (clock.Elapsed.TotalSeconds < 170)
            {
                Keep(
                    new UrumiWheels
                    {
                        Lean = R(0.4f, 1.3f),
                        Right = R(0.05f, 0.45f),
                        Left = R(-0.45f, -0.2f),
                        High = R(0f, 0.55f),
                        Ahead = R(0.1f, 0.42f),
                        Radius = R(0.12f, 0.30f),
                        Lead = R(0.6f, 1.9f),
                        Way = rnd.Next(2) * 2 - 1,
                        Rate = R(1.0f, 2.1f),
                    }
                );
            }

            while (clock.Elapsed.TotalSeconds < 330)
            {
                all.Sort((a, b) => b.score.CompareTo(a.score));
                UrumiWheels w = all[rnd.Next(8)].w;
                float k = 0.12f;
                w.Lean += R(-k, k) * 1.5f;
                w.Right += R(-k, k) * 0.6f;
                w.Left += R(-k, k) * 0.6f;
                w.High += R(-k, k) * 0.6f;
                w.Ahead += R(-k, k) * 0.5f;
                w.Radius = Mathf.Clamp(w.Radius + R(-k, k) * 0.4f, 0.03f, 0.3f);
                w.Lead += R(-k, k) * 2f;
                w.Rate = Mathf.Clamp(w.Rate + R(-k, k), 1.0f, 2.0f);
                w.Left = Mathf.Min(w.Left, -0.2f);
                w.Lean = Mathf.Abs(w.Lean) < 0.4f ? 0.4f : w.Lean;
                Keep(w);
            } // over to his left too, or it is only a wheel on the right
            all.Sort((a, b) => b.score.CompareTo(a.score));
            for (int i = 0; i < 12; i++)
            {
                var (score, say, w) = all[i];
                Debug.Log(
                    $"IDUKKI_WHIRL {score:0.00} {say} | {w.Lean:0.00}f, {w.Right:0.00}f, {w.Left:0.00}f, {w.High:0.00}f, {w.Ahead:0.00}f, "
                        + $"{w.Radius:0.00}f, {w.Lead:0.00}f, {w.Way:0}f, {w.Rate:0.00}f"
                );
            }
            Debug.Log($"IDUKKI_WHIRL {all.Count} tried");
        }
    }
}
