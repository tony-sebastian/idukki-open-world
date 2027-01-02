using System;
using System.Collections;
using System.Linq;
using Idukki.Player;
using OpenWorld.Cameras;
using OpenWorld.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Idukki.Tests.Play
{
    public sealed partial class DrivingPlayTests
    {
        /// <summary>The studio of the film of how he moves: a grey floor high above everything, an eye, and what it looks at.</summary>
        sealed partial class MovementFilm
        {
            static readonly Key[] s_none = Array.Empty<Key>();
            static readonly Key[] s_walk = { Key.W };
            static readonly Key[] s_run = { Key.W, Key.LeftShift };

            readonly DrivingPlayTests _test;
            readonly string _folder;
            readonly string _only;
            readonly PlayerWalker _walker;
            readonly Animator _body;
            readonly OnFootCamera _view;
            readonly Vector3 _floor;
            readonly GameObject _stage = new GameObject("Film floor");
            readonly Camera _eye = new GameObject("Film eye").AddComponent<Camera>();
            readonly MotionNotes _notes = new GameObject("Notes").AddComponent<MotionNotes>();
            Vector3 _seen;

            public MovementFilm(DrivingPlayTests test, string folder, string only)
            {
                _test = test;
                _folder = folder;
                _only = only;
                _walker = test._player.GetComponent<PlayerWalker>();
                _view = Object.FindAnyObjectByType<OnFootCamera>();
                _view.ThirdPerson = true;
                _body = Object.FindAnyObjectByType<PlayerBody>().GetComponent<Animator>();
                _body.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                _floor = _startPosition + Vector3.up * 260f;
                _eye.enabled = false;
                _eye.clearFlags = CameraClearFlags.SolidColor;
                _eye.backgroundColor = new Color(0.60f, 0.66f, 0.72f);
                _eye.farClipPlane = 90f;
                _eye.nearClipPlane = 0.1f;
                _eye.fieldOfView = 26f;
                _notes.enabled = false;
                _notes.Body = _body;
                _notes.Walker = _walker;
                _notes.Eye = _eye;
                BuildFloor();
            }

            public void Dispose()
            {
                Object.Destroy(_stage);
                Object.Destroy(_eye.gameObject);
                Object.Destroy(_notes.gameObject);
                _test.Hold();
            }

            bool Wanted(string scene) => string.IsNullOrEmpty(_only) || _only.Split(',').Contains(scene);

            static Material Paint(float g)
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                m.SetColor("_BaseColor", new Color(g, g, g * 1.03f));
                m.SetFloat("_Smoothness", 0.1f);
                return m;
            }

            void Box(Vector3 at, Vector3 size, Material m, bool solid = true, Quaternion? turn = null)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.transform.SetParent(_stage.transform);
                g.transform.SetPositionAndRotation(_floor + at, turn ?? Quaternion.identity);
                g.transform.localScale = size;
                g.GetComponent<Renderer>().sharedMaterial = m;
                if (!solid)
                {
                    Object.DestroyImmediate(g.GetComponent<Collider>());
                }
            }

            // A line every metre and a darker one every five; a block to climb, a stage to fall from, a slope and stairs.
            void BuildFloor()
            {
                Material thin = Paint(0.62f);
                Material thick = Paint(0.16f);
                Material block = Paint(0.5f);
                Box(new Vector3(0f, -0.5f, 0f), new Vector3(120f, 1f, 120f), Paint(0.42f));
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
            }

            // The eye goes after him softly, and jumps where he was put somewhere else.
            void Follow()
            {
                Vector3 at = _body.transform.position;
                _seen = Vector3.Lerp(_seen, at, _seen == Vector3.zero || (_seen - at).sqrMagnitude > 25f ? 1f : 0.35f);
            }

            void Side(Camera c)
            {
                Follow();
                c.transform.position = _seen + new Vector3(5.2f, 1.35f, 1.6f);
                c.transform.LookAt(_seen + Vector3.up * 0.9f);
            }

            void Front(Camera c)
            {
                Follow();
                c.transform.position = _seen + new Vector3(0.9f, 1.35f, 5.4f);
                c.transform.LookAt(_seen + Vector3.up * 0.9f);
            }

            void Swimmer(Camera c)
            {
                Follow();
                c.transform.position = _seen + new Vector3(5.6f, 0.9f, 1.2f);
                c.transform.LookAt(_seen + Vector3.up * 0.5f);
            }

            void Diver(Camera c)
            {
                Follow();
                c.transform.position = _seen + new Vector3(7.5f, 1.2f, 1.5f);
                c.transform.LookAt(_seen + Vector3.up * 0.6f);
            }

            // Near enough to see a seam: his chest, waist and hips fill the picture, from a little to either side of straight ahead.
            void NearLeft(Camera c)
            {
                Vector3 at = _body.transform.position;
                c.transform.position = at + new Vector3(0.75f, 1.15f, 1.75f);
                c.transform.LookAt(at + new Vector3(0f, 1.02f, 0f));
            }

            void NearRight(Camera c)
            {
                Vector3 at = _body.transform.position;
                c.transform.position = at + new Vector3(-0.75f, 1.15f, 1.75f);
                c.transform.LookAt(at + new Vector3(0f, 1.02f, 0f));
            }

            // The mundu folded up: the owner does not want the hem's kara as a line across his back.
            void Behind(Camera c)
            {
                Vector3 at = _body.transform.position;
                c.transform.position = at + new Vector3(0.5f, 1.2f, -2.3f);
                c.transform.LookAt(at + new Vector3(0f, 0.85f, 0f));
            }

            void BesideHim(Camera c)
            {
                Vector3 at = _body.transform.position;
                c.transform.position = at + new Vector3(2.3f, 1.1f, -0.3f);
                c.transform.LookAt(at + new Vector3(0f, 0.85f, 0f));
            }

            // His right hand, close: fingers are judged here, not from across the road.
            void Hand(Camera c)
            {
                Vector3 hand = _body.GetBoneTransform(HumanBodyBones.RightHand).position;
                c.transform.position = hand + _body.transform.right * 0.62f + _body.transform.forward * 0.30f + Vector3.up * 0.06f;
                c.transform.LookAt(hand + Vector3.down * 0.06f);
            }

            void Begin(string name, float floor, Action<Camera> aim)
            {
                _seen = Vector3.zero;
                _notes.Aim = aim;
                _notes.Floor = floor;
                _notes.Begin(_folder + name);
            }

            void End(string name)
            {
                _test.Hold();
                _notes.End();
                _notes.Every = 2;
                _eye.farClipPlane = 90f;
                Debug.Log("IDUKKI_FILM " + name);
            }

            IEnumerator Place(Vector3 at, float yaw)
            {
                _test.Hold();
                _walker.Teleport(_floor + at + Vector3.up * 0.06f, yaw);
                yield return Seconds(1.2f);
            }

            IEnumerator Scene(string name, Vector3 at, Action<Camera> aim, params (float seconds, Key[] keys)[] list)
            {
                if (!Wanted(name))
                {
                    yield break;
                }

                yield return Place(at, 0f);
                Begin(name, _floor.y, aim);
                yield return Do(list);
                End(name);
            }

            IEnumerator Do(params (float seconds, Key[] keys)[] list)
            {
                foreach ((float seconds, Key[] keys) in list)
                {
                    _test.Hold(keys);
                    yield return Seconds(seconds);
                }
            }
        }
    }
}
