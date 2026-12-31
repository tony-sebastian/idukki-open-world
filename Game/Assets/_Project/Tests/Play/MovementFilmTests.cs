using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Idukki.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Idukki.Tests.Play
{
    /// <summary>
    /// Films of how he moves, always the same list of things done with the real keys, on a floor with a line every metre, in the village and through his own
    /// eyes, and with them where every bone was in every frame. For judging by eye and by
    /// Tools/dev/measure_motion.py (docs/CHARACTERS.md, "Measuring a movement"). The first of them is the baseline that every later one is shown beside.
    /// </summary>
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
            private static readonly float[] collection = new[] { 0f, 0f, 0f, 0f, 0f, 0f, 0f };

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

                Vector3 body = Body.transform.position;
                Vector3 walker = Walker.transform.position;
                Vector3 v = Walker.Velocity;
                _all.AddRange(
                    new[]
                    {
                        Time.time,
                        Time.deltaTime,
                        body.x,
                        body.y,
                        body.z,
                        Body.transform.eulerAngles.y,
                        walker.x,
                        walker.y,
                        walker.z,
                        v.x,
                        v.y,
                        v.z,
                        Body.speed,
                        (float)Walker.Now,
                        Floor,
                    }
                );
                foreach (Transform b in _bones)
                {
                    if (!b)
                    {
                        _all.AddRange(collection);
                        continue;
                    }
                    Vector3 p = b.position;
                    Quaternion q = b.localRotation;
                    _all.AddRange(new[] { p.x, p.y, p.z, q.x, q.y, q.z, q.w });
                }
                if (Eye && _frame++ % Every == 0)
                {
                    Aim?.Invoke(Eye);
                    Eye.targetTexture = _target;
                    Eye.Render();
                    RenderTexture.active = _target;
                    _shot.ReadPixels(new Rect(0, 0, 848, 480), 0, 0);
                    RenderTexture.active = null;
                    File.WriteAllBytes($"{Folder}/{_pictures++:0000}.jpg", _shot.EncodeToJPG(93));
                }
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

        [UnityTest, Explicit, Timeout(3000000)]
        public IEnumerator FilmOfHowHeMoves()
        {
            if (System.Environment.GetEnvironmentVariable("IDUKKI_MUNDU") == "down")
            {
                foreach (var worn in Object.FindObjectsByType<Idukki.People.Mundu>())
                {
                    worn.Wear(false); // filmed with the mundu let down
                }
            }

            string sky = System.Environment.GetEnvironmentVariable("IDUKKI_WEATHER");
            if (!string.IsNullOrEmpty(sky) && Idukki.World.Weather.Instance)
            {
                // filmed in that weather, for the wind in his clothes
                Idukki.World.Weather.Instance.Set(System.Enum.Parse<World.Weather.Kind>(sky), true, true);
            }

            string label = System.Environment.GetEnvironmentVariable("IDUKKI_FILM");
            if (string.IsNullOrEmpty(label))
            {
                label = "now";
            }

            string only = System.Environment.GetEnvironmentVariable("IDUKKI_SCENES");
            string folder = $"Builds/Previews/move/{label}/";
            bool Wanted(string scene) => string.IsNullOrEmpty(only) || only.Split(',').Contains(scene);
            yield return OnFoot();
            var walker = _player.GetComponent<PlayerWalker>();
            var view = Object.FindAnyObjectByType<Idukki.Cameras.OnFootCamera>();
            var body = Object.FindAnyObjectByType<PlayerBody>().GetComponent<Animator>();
            body.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            view.ThirdPerson = true;
            // The floor: high above everything, grey, with a line every metre and a darker one every five; a block to climb, a stage to fall from, a slope and
            // stairs.
            Vector3 o = _startPosition + Vector3.up * 260f;
            var stage = new GameObject("Film floor");
            Material Paint(float g)
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                m.SetColor("_BaseColor", new Color(g, g, g * 1.03f));
                m.SetFloat("_Smoothness", 0.1f);
                return m;
            }
            Material ground = Paint(0.42f);
            Material thin = Paint(0.62f);
            Material thick = Paint(0.16f);
            Material block = Paint(0.5f);
            GameObject Box(Vector3 at, Vector3 size, Material m, bool solid = true, Quaternion? turn = null)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.transform.SetParent(stage.transform);
                g.transform.SetPositionAndRotation(o + at, turn ?? Quaternion.identity);
                g.transform.localScale = size;
                g.GetComponent<Renderer>().sharedMaterial = m;
                if (!solid)
                {
                    Object.DestroyImmediate(g.GetComponent<Collider>());
                }

                return g;
            }
            Box(new Vector3(0f, -0.5f, 0f), new Vector3(120f, 1f, 120f), ground);
            for (int i = -40; i <= 40; i++)
            {
                Material m = i % 5 == 0 ? thick : thin;
                Box(new Vector3(0f, 0.001f, i), new Vector3(80f, 0.004f, 0.03f), m, false);
                Box(new Vector3(i, 0.001f, 0f), new Vector3(0.03f, 0.004f, 80f), m, false);
            }
            Box(new Vector3(20f, 0.55f, 6f), new Vector3(4f, 1.1f, 3f), block);
            Box(new Vector3(-20f, 1.25f, 0f), new Vector3(4f, 2.5f, 8f), block);
            Box(new Vector3(32f, 0f, 10f), new Vector3(4f, 0.4f, 16f), block, true, Quaternion.Euler(-14f, 0f, 0f));
            for (int i = 0; i < 10; i++)
            {
                Box(new Vector3(-32f, 0.085f * (i + 1), 4f + i * 0.3f), new Vector3(4f, 0.17f * (i + 1), 0.3f), block);
            }

            var eye = new GameObject("Film eye").AddComponent<Camera>();
            eye.enabled = false;
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = new Color(0.60f, 0.66f, 0.72f);
            eye.farClipPlane = 90f;
            eye.nearClipPlane = 0.1f;
            eye.fieldOfView = 26f;
            var notes = new GameObject("Notes").AddComponent<MotionNotes>();
            notes.enabled = false;
            notes.Body = body;
            notes.Walker = walker;
            notes.Eye = eye;
            Vector3 seen = Vector3.zero;
            void Side(Camera c)
            {
                Vector3 at = body.transform.position;
                seen = Vector3.Lerp(seen, at, seen == Vector3.zero || (seen - at).sqrMagnitude > 25f ? 1f : 0.35f);
                c.transform.position = seen + new Vector3(5.2f, 1.35f, 1.6f);
                c.transform.LookAt(seen + Vector3.up * 0.9f);
            }
            void Front(Camera c)
            {
                Vector3 at = body.transform.position;
                seen = Vector3.Lerp(seen, at, seen == Vector3.zero || (seen - at).sqrMagnitude > 25f ? 1f : 0.35f);
                c.transform.position = seen + new Vector3(0.9f, 1.35f, 5.4f);
                c.transform.LookAt(seen + Vector3.up * 0.9f);
            }
            IEnumerator Place(Vector3 at, float yaw)
            {
                Hold();
                walker.Teleport(o + at + Vector3.up * 0.06f, yaw);
                yield return Seconds(1.2f);
            }
            IEnumerator Scene(string name, Vector3 at, float yaw, System.Action<Camera> aim, IEnumerator doing)
            {
                if (!Wanted(name))
                {
                    yield break;
                }

                yield return Place(at, yaw);
                seen = Vector3.zero;
                notes.Aim = aim;
                notes.Floor = o.y;
                notes.Begin(folder + name);
                yield return doing;
                Hold();
                notes.End();
                Debug.Log("IDUKKI_FILM " + name);
            }
            IEnumerator Do(params (float seconds, Key[] keys)[] list)
            {
                foreach ((float seconds, Key[] keys) in list)
                {
                    Hold(keys);
                    yield return Seconds(seconds);
                }
            }
            Key[] none = System.Array.Empty<Key>();
            Key[] w = { Key.W };
            Key[] run = { Key.W, Key.LeftShift };

            yield return Scene("stand", Vector3.zero, 0f, Front, Do((14f, none)));
            // His clothes by his keys: shirt off, mundu off, and both on again.
            Key[] shirt = { Key.H };
            Key[] mundu = { Key.J };
            Key[] fold = { Key.G };
            // Near enough to see a seam: his chest, waist and hips fill the picture, from a little to either side of straight ahead.
            void NearLeft(Camera c)
            {
                Vector3 at = body.transform.position;
                c.transform.position = at + new Vector3(0.75f, 1.15f, 1.75f);
                c.transform.LookAt(at + new Vector3(0f, 1.02f, 0f));
            }
            void NearRight(Camera c)
            {
                Vector3 at = body.transform.position;
                c.transform.position = at + new Vector3(-0.75f, 1.15f, 1.75f);
                c.transform.LookAt(at + new Vector3(0f, 1.02f, 0f));
            }
            yield return Scene(
                "clothes_near",
                Vector3.zero,
                0f,
                NearLeft,
                Do(
                    (1.5f, none),
                    (0.1f, shirt),
                    (1.5f, none),
                    (0.1f, mundu),
                    (1.5f, none),
                    (0.1f, shirt),
                    (1.5f, none),
                    (0.1f, mundu),
                    (1.5f, none)
                )
            );
            yield return Scene(
                "clothes_near_right",
                Vector3.zero,
                0f,
                NearRight,
                Do(
                    (1.5f, none),
                    (0.1f, shirt),
                    (1.5f, none),
                    (0.1f, mundu),
                    (1.5f, none),
                    (0.1f, shirt),
                    (1.5f, none),
                    (0.1f, mundu),
                    (1.5f, none)
                )
            );
            // The mundu folded up, from behind and from the side: the owner does not want the hem's kara as a line across his back.
            void Behind(Camera c)
            {
                Vector3 at = body.transform.position;
                c.transform.position = at + new Vector3(0.5f, 1.2f, -2.3f);
                c.transform.LookAt(at + new Vector3(0f, 0.85f, 0f));
            }
            void BesideHim(Camera c)
            {
                Vector3 at = body.transform.position;
                c.transform.position = at + new Vector3(2.3f, 1.1f, -0.3f);
                c.transform.LookAt(at + new Vector3(0f, 0.85f, 0f));
            }
            yield return Scene(
                "mundu_behind",
                Vector3.zero,
                0f,
                Behind,
                Do((1.5f, none), (0.1f, shirt), (2f, none), (0.1f, fold), (2.5f, none), (0.1f, shirt), (2f, none), (0.1f, fold), (1f, none))
            );
            yield return Scene(
                "mundu_beside",
                Vector3.zero,
                0f,
                BesideHim,
                Do((1.5f, none), (0.1f, fold), (2.5f, none), (0.1f, fold), (1f, none))
            );
            yield return Scene(
                "clothes",
                Vector3.zero,
                0f,
                Front,
                Do(
                    (2f, none),
                    (0.1f, shirt),
                    (2.5f, none),
                    (0.1f, mundu),
                    (2.5f, none),
                    (0.1f, shirt),
                    (2.5f, none),
                    (0.1f, mundu),
                    (2.5f, none)
                )
            );
            // And the mundu folded up over a bare chest.
            yield return Scene(
                "clothes_bare",
                Vector3.zero,
                0f,
                Front,
                Do((1f, none), (0.1f, shirt), (2f, none), (0.1f, fold), (2.5f, none), (0.1f, fold), (2f, none), (0.1f, shirt), (1.5f, none))
            );
            yield return Scene("walk", new Vector3(0f, 0f, -12f), 0f, Side, Do((0.6f, none), (6f, w), (1.6f, none)));
            yield return Scene("walk_front", new Vector3(3f, 0f, -12f), 0f, Front, Do((4.5f, w)));
            yield return Scene("run", new Vector3(0f, 0f, -20f), 0f, Side, Do((0.6f, none), (4.5f, run), (1.8f, none)));
            yield return Scene(
                "start_stop",
                new Vector3(0f, 0f, -8f),
                0f,
                Side,
                Do((0.4f, none), (1.1f, w), (0.9f, none), (1.4f, w), (1f, none), (1f, run), (1.2f, none))
            );
            yield return Scene(
                "turns",
                new Vector3(0f, 0f, -4f),
                0f,
                Side,
                Do(
                    (1.4f, w),
                    (1.3f, new[] { Key.D }),
                    (1.3f, new[] { Key.S }),
                    (1.3f, new[] { Key.A }),
                    (1.3f, w),
                    (1.5f, new[] { Key.S }),
                    (1f, none)
                )
            );
            yield return Scene(
                "run_turns",
                new Vector3(0f, 0f, -6f),
                0f,
                Side,
                Do((1.4f, run), (1.2f, new[] { Key.D, Key.LeftShift }), (1.4f, new[] { Key.S, Key.LeftShift }), (1.4f, run), (1f, none))
            );
            yield return Scene(
                "jump",
                new Vector3(0f, 0f, -6f),
                0f,
                Side,
                Do(
                    (0.5f, none),
                    (0.1f, new[] { Key.Space }),
                    (1.6f, none),
                    (1.5f, run),
                    (0.1f, new[] { Key.W, Key.LeftShift, Key.Space }),
                    (1.8f, run),
                    (1f, none)
                )
            );
            yield return Scene("fall", new Vector3(-20f, 2.5f, 1f), 0f, Side, Do((0.4f, none), (2.4f, w), (1.6f, none)));
            yield return Scene(
                "climb",
                new Vector3(20f, 0f, 2.6f),
                0f,
                Side,
                Do((0.6f, w), (0.1f, new[] { Key.W, Key.Space }), (1.8f, w), (1f, none))
            );
            yield return Scene("slope", new Vector3(32f, 0f, 0f), 0f, Side, Do((0.4f, none), (7f, w), (1f, none)));
            yield return Scene("stairs", new Vector3(-32f, 0f, 1.6f), 0f, Side, Do((0.4f, none), (4f, w), (1f, none)));
            Transform hand = body.GetBoneTransform(HumanBodyBones.RightHand); // his right hand, close: fingers are judged here, not from across the road
            void Hand(Camera c)
            {
                c.transform.position = hand.position + body.transform.right * 0.62f + body.transform.forward * 0.30f + Vector3.up * 0.06f;
                c.transform.LookAt(hand.position + Vector3.down * 0.06f);
            }
            yield return Scene(
                "hand_close",
                new Vector3(6f, 0f, -12f),
                0f,
                Hand,
                Do((2.5f, none), (4f, w), (1f, none), (2.5f, run), (1f, none))
            );
            // In deep water, with no water drawn so that all of him is seen: afloat, swimming, all out, stopping, down, along the bottom, up.
            if (Wanted("swim"))
            {
                void Swimmer(Camera c)
                {
                    Vector3 at = body.transform.position;
                    seen = Vector3.Lerp(seen, at, seen == Vector3.zero || (seen - at).sqrMagnitude > 25f ? 1f : 0.35f);
                    c.transform.position = seen + new Vector3(5.6f, 0.9f, 1.2f);
                    c.transform.LookAt(seen + Vector3.up * 0.5f);
                }
                Tank(9f);
                Hold();
                walker.Teleport(_tankTop + Vector3.up * 0.6f, 0f);
                yield return Seconds(4f);
                seen = Vector3.zero;
                notes.Aim = Swimmer;
                notes.Floor = _tankTop.y;
                notes.Every = 4;
                eye.farClipPlane = 14f;
                notes.Begin(folder + "swim"); // only him: the world below would cost two seconds a picture
                yield return Do(
                    (2.5f, none),
                    (4f, w),
                    (2.5f, run),
                    (1.5f, none),
                    (2f, new[] { Key.W, Key.LeftCtrl }),
                    (2f, w),
                    (3f, new[] { Key.Space }),
                    (1f, none)
                );
                Hold();
                notes.End();
                notes.Every = 2;
                eye.farClipPlane = 90f;
                Debug.Log("IDUKKI_FILM swim");
                yield return Drained();
            }
            // From a jetty a metre over deep water he runs and jumps: a dive. Then he swims on to a shelf a metre under the surface and gets his feet under
            // him.
            if (Wanted("dive"))
            {
                void Diver(Camera c)
                {
                    Vector3 at = body.transform.position;
                    seen = Vector3.Lerp(seen, at, seen == Vector3.zero || (seen - at).sqrMagnitude > 25f ? 1f : 0.35f);
                    c.transform.position = seen + new Vector3(7.5f, 1.2f, 1.5f);
                    c.transform.LookAt(seen + Vector3.up * 0.6f);
                }
                Tank(9f);
                GameObject jetty = Platform(_tankTop + new Vector3(0f, 1f, -5f), new Vector3(3f, 0.4f, 10f));
                GameObject shelf = Platform(_tankTop + new Vector3(0f, -1f, 22f), new Vector3(12f, 1f, 16f));
                // The tank is water to swim in, with no surface to see: a sheet over it for the film, or from above he would seem to swim in the air.
                GameObject sheet = GameObject.CreatePrimitive(PrimitiveType.Plane);
                Object.Destroy(sheet.GetComponent<Collider>());
                sheet.transform.position = _tankTop + new Vector3(0f, 0f, 10f);
                sheet.transform.localScale = new Vector3(6f, 1f, 12f);
                var wet = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                wet.SetFloat("_Surface", 1f);
                wet.SetOverrideTag("RenderType", "Transparent");
                wet.SetFloat("_SrcBlend", 5f);
                wet.SetFloat("_DstBlend", 10f);
                wet.SetFloat("_ZWrite", 0f);
                wet.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                wet.renderQueue = 3000;
                wet.SetColor("_BaseColor", new Color(0.10f, 0.32f, 0.30f, 0.6f));
                sheet.GetComponent<Renderer>().sharedMaterial = wet;
                Hold();
                walker.Teleport(_tankTop + new Vector3(0f, 1.06f, -8f), 0f);
                yield return Seconds(1.2f);
                seen = Vector3.zero;
                notes.Aim = Diver;
                notes.Floor = _tankTop.y;
                notes.Every = 4;
                eye.farClipPlane = 30f;
                notes.Begin(folder + "dive");
                Hold(run);
                while (walker.transform.position.z < _tankTop.z - 1.1f)
                {
                    yield return null; // to the end of the jetty at a run, and off it
                }

                yield return Do((0.1f, new[] { Key.W, Key.LeftShift, Key.Space }), (2.6f, w), (8f, w), (2f, none));
                Hold();
                notes.End();
                notes.Every = 2;
                eye.farClipPlane = 90f;
                Debug.Log("IDUKKI_FILM dive");
                Object.Destroy(jetty);
                Object.Destroy(shelf);
                Object.Destroy(sheet);
                Object.Destroy(wet);
                yield return Drained();
            }
            if (Wanted("hands"))
            {
                view.ThirdPerson = false;
                yield return Place(new Vector3(0f, 0f, -10f), 0f);
                notes.Aim = c =>
                {
                    Camera main = Camera.main;
                    c.transform.SetPositionAndRotation(main.transform.position, main.transform.rotation * Quaternion.Euler(38f, 0f, 0f));
                    c.fieldOfView = 62f;
                    c.nearClipPlane = 0.05f;
                };
                notes.Floor = o.y;
                notes.Begin(folder + "hands");
                yield return Do((2f, none), (3f, w), (2f, run), (1.5f, none));
                notes.End();
                view.ThirdPerson = true;
                eye.fieldOfView = 26f;
                eye.nearClipPlane = 0.1f;
            }
            if (Wanted("vehicle"))
            {
                Quaternion facing = Quaternion.Euler(0f, 0f, 0f);
                _vehicle.Teleport(o + new Vector3(0f, 0.7f, 20f), facing);
                yield return Place(new Vector3(2.6f, 0f, 19.5f), -90f);
                notes.Aim = c =>
                {
                    c.transform.position = o + new Vector3(6.2f, 2.0f, 23.4f);
                    c.transform.LookAt(o + new Vector3(0.6f, 0.95f, 19.9f));
                };
                notes.Floor = o.y;
                notes.Begin(folder + "vehicle");
                yield return Do((0.5f, none), (0.1f, new[] { Key.F }), (2.6f, none), (0.1f, new[] { Key.F }), (2.2f, none));
                notes.End();
            }
            Object.Destroy(stage);
            yield return null;
            if (Wanted("village"))
            {
                walker.Teleport(_startPosition + _startRotation * new Vector3(2.5f, 0.4f, -2f), _startRotation.eulerAngles.y);
                yield return Settled();
                yield return Seconds(1f);
                eye.farClipPlane = 1500f;
                eye.clearFlags = CameraClearFlags.Skybox;
                notes.Every = 4;
                seen = Vector3.zero;
                notes.Aim = c =>
                {
                    Vector3 at = body.transform.position;
                    c.transform.position = at + _startRotation * new Vector3(-2.6f, 1.6f, 4.6f);
                    c.transform.LookAt(at + Vector3.up * 0.95f);
                };
                notes.Floor = _startPosition.y;
                notes.Begin(folder + "village");
                yield return Do((0.8f, none), (4f, w), (2f, run), (1.2f, none));
                notes.End();
            }
            Object.Destroy(eye.gameObject);
            Object.Destroy(notes.gameObject);
            Hold();
        }
    }
}
