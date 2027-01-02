using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Idukki.Tests.Play
{
    public sealed partial class DrivingPlayTests
    {
        sealed partial class MovementFilm
        {
            // By his keys: shirt off, mundu off, and both on again; the mundu folded up.
            static readonly Key[] s_shirt = { Key.H };
            static readonly Key[] s_mundu = { Key.J };
            static readonly Key[] s_fold = { Key.G };

            public IEnumerator Everything()
            {
                yield return Scene("stand", Vector3.zero, Front, (14f, s_none));
                yield return Clothes();
                yield return OnTheFlat();
                yield return UpAndDown();
                yield return Swims();
                yield return Dives();
                yield return ThroughHisEyes();
                yield return GetsIn();
                Object.Destroy(_stage);
                yield return null;
                yield return InTheVillage();
            }

            static (float, Key[])[] OffAndOnAgain(float first, float between) =>
                new[]
                {
                    (first, s_none),
                    (0.1f, s_shirt),
                    (between, s_none),
                    (0.1f, s_mundu),
                    (between, s_none),
                    (0.1f, s_shirt),
                    (between, s_none),
                    (0.1f, s_mundu),
                    (between, s_none),
                };

            IEnumerator Clothes()
            {
                Vector3 o = Vector3.zero;
                yield return Scene("clothes_near", o, NearLeft, OffAndOnAgain(1.5f, 1.5f));
                yield return Scene("clothes_near_right", o, NearRight, OffAndOnAgain(1.5f, 1.5f));
                (float, Key[]) off = (0.1f, s_shirt);
                (float, Key[]) fold = (0.1f, s_fold);
                (float, Key[]) wait = (2f, s_none);
                (float, Key[]) look = (2.5f, s_none);
                yield return Scene("mundu_behind", o, Behind, (1.5f, s_none), off, wait, fold, look, off, wait, fold, (1f, s_none));
                yield return Scene("mundu_beside", o, BesideHim, (1.5f, s_none), fold, look, fold, (1f, s_none));
                yield return Scene("clothes", o, Front, OffAndOnAgain(2f, 2.5f));
                yield return Scene("clothes_bare", o, Front, (1f, s_none), off, wait, fold, look, fold, wait, off, (1.5f, s_none));
            }

            IEnumerator OnTheFlat()
            {
                Key[] right = { Key.D };
                Key[] back = { Key.S };
                Key[] left = { Key.A };
                (float, Key[]) still = (1f, s_none);
                yield return Scene("walk", new Vector3(0f, 0f, -12f), Side, (0.6f, s_none), (6f, s_walk), (1.6f, s_none));
                yield return Scene("walk_front", new Vector3(3f, 0f, -12f), Front, (4.5f, s_walk));
                yield return Scene("run", new Vector3(0f, 0f, -20f), Side, (0.6f, s_none), (4.5f, s_run), (1.8f, s_none));
                yield return Scene(
                    "start_stop",
                    new Vector3(0f, 0f, -8f),
                    Side,
                    (0.4f, s_none),
                    (1.1f, s_walk),
                    (0.9f, s_none),
                    (1.4f, s_walk),
                    still,
                    (1f, s_run),
                    (1.2f, s_none)
                );
                yield return Scene(
                    "turns",
                    new Vector3(0f, 0f, -4f),
                    Side,
                    (1.4f, s_walk),
                    (1.3f, right),
                    (1.3f, back),
                    (1.3f, left),
                    (1.3f, s_walk),
                    (1.5f, back),
                    still
                );
                Key[] runRight = { Key.D, Key.LeftShift };
                Key[] runBack = { Key.S, Key.LeftShift };
                yield return Scene(
                    "run_turns",
                    new Vector3(0f, 0f, -6f),
                    Side,
                    (1.4f, s_run),
                    (1.2f, runRight),
                    (1.4f, runBack),
                    (1.4f, s_run),
                    still
                );
                yield return Scene(
                    "hand_close",
                    new Vector3(6f, 0f, -12f),
                    Hand,
                    (2.5f, s_none),
                    (4f, s_walk),
                    still,
                    (2.5f, s_run),
                    still
                );
            }

            IEnumerator UpAndDown()
            {
                Key[] jump = { Key.Space };
                Key[] leap = { Key.W, Key.LeftShift, Key.Space };
                Key[] up = { Key.W, Key.Space };
                (float, Key[]) still = (1f, s_none);
                yield return Scene(
                    "jump",
                    new Vector3(0f, 0f, -6f),
                    Side,
                    (0.5f, s_none),
                    (0.1f, jump),
                    (1.6f, s_none),
                    (1.5f, s_run),
                    (0.1f, leap),
                    (1.8f, s_run),
                    still
                );
                yield return Scene("fall", new Vector3(-20f, 2.5f, 1f), Side, (0.4f, s_none), (2.4f, s_walk), (1.6f, s_none));
                yield return Scene("climb", new Vector3(20f, 0f, 2.6f), Side, (0.6f, s_walk), (0.1f, up), (1.8f, s_walk), still);
                yield return Scene("slope", new Vector3(32f, 0f, 0f), Side, (0.4f, s_none), (7f, s_walk), still);
                yield return Scene("stairs", new Vector3(-32f, 0f, 1.6f), Side, (0.4f, s_none), (4f, s_walk), still);
            }

            // In deep water, with no water drawn so that all of him is seen: afloat, swimming, all out, stopping, down, along the bottom, up.
            IEnumerator Swims()
            {
                if (!Wanted("swim"))
                {
                    yield break;
                }

                _test.Tank(9f);
                _test.Hold();
                _walker.Teleport(_test._tankTop + Vector3.up * 0.6f, 0f);
                yield return Seconds(4f);
                _notes.Every = 4;
                _eye.farClipPlane = 14f; // only him: the world below would cost two seconds a picture
                Begin("swim", _test._tankTop.y, Swimmer);
                yield return Do(
                    (2.5f, s_none),
                    (4f, s_walk),
                    (2.5f, s_run),
                    (1.5f, s_none),
                    (2f, new[] { Key.W, Key.LeftCtrl }),
                    (2f, s_walk),
                    (3f, new[] { Key.Space }),
                    (1f, s_none)
                );
                End("swim");
                yield return _test.Drained();
            }

            // From a jetty a metre over deep water he runs and jumps: a dive. Then he swims on to a shelf a metre under the surface and gets his feet under
            // him.
            IEnumerator Dives()
            {
                if (!Wanted("dive"))
                {
                    yield break;
                }

                _test.Tank(9f);
                Vector3 top = _test._tankTop;
                GameObject jetty = Platform(top + new Vector3(0f, 1f, -5f), new Vector3(3f, 0.4f, 10f));
                GameObject shelf = Platform(top + new Vector3(0f, -1f, 22f), new Vector3(12f, 1f, 16f));
                GameObject sheet = SheetOfWater(top + new Vector3(0f, 0f, 10f));
                _test.Hold();
                _walker.Teleport(top + new Vector3(0f, 1.06f, -8f), 0f);
                yield return Seconds(1.2f);
                _notes.Every = 4;
                _eye.farClipPlane = 30f;
                Begin("dive", top.y, Diver);
                _test.Hold(s_run);
                while (_walker.transform.position.z < top.z - 1.1f)
                {
                    yield return null; // to the end of the jetty at a run, and off it
                }

                yield return Do((0.1f, new[] { Key.W, Key.LeftShift, Key.Space }), (2.6f, s_walk), (8f, s_walk), (2f, s_none));
                End("dive");
                Object.Destroy(jetty);
                Object.Destroy(shelf);
                Object.Destroy(sheet);
                yield return _test.Drained();
            }

            // The tank is water to swim in, with no surface to see: a sheet over it, or from above he would seem to swim in the air.
            static GameObject SheetOfWater(Vector3 at)
            {
                GameObject sheet = GameObject.CreatePrimitive(PrimitiveType.Plane);
                Object.Destroy(sheet.GetComponent<Collider>());
                sheet.transform.position = at;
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
                return sheet;
            }

            IEnumerator ThroughHisEyes()
            {
                if (!Wanted("hands"))
                {
                    yield break;
                }

                _view.ThirdPerson = false;
                yield return Place(new Vector3(0f, 0f, -10f), 0f);
                _eye.fieldOfView = 62f;
                _eye.nearClipPlane = 0.05f;
                Begin("hands", _floor.y, c =>
                {
                    Transform main = Camera.main.transform;
                    c.transform.SetPositionAndRotation(main.position, main.rotation * Quaternion.Euler(38f, 0f, 0f));
                });
                yield return Do((2f, s_none), (3f, s_walk), (2f, s_run), (1.5f, s_none));
                End("hands");
                _view.ThirdPerson = true;
                _eye.fieldOfView = 26f;
                _eye.nearClipPlane = 0.1f;
            }

            IEnumerator GetsIn()
            {
                if (!Wanted("vehicle"))
                {
                    yield break;
                }

                _test._vehicle.Teleport(_floor + new Vector3(0f, 0.7f, 20f), Quaternion.identity);
                yield return Place(new Vector3(2.6f, 0f, 19.5f), -90f);
                Begin("vehicle", _floor.y, c =>
                {
                    c.transform.position = _floor + new Vector3(6.2f, 2.0f, 23.4f);
                    c.transform.LookAt(_floor + new Vector3(0.6f, 0.95f, 19.9f));
                });
                Key[] door = { Key.F };
                yield return Do((0.5f, s_none), (0.1f, door), (2.6f, s_none), (0.1f, door), (2.2f, s_none));
                End("vehicle");
            }

            IEnumerator InTheVillage()
            {
                if (!Wanted("village"))
                {
                    yield break;
                }

                Quaternion way = _startRotation;
                _walker.Teleport(_startPosition + way * new Vector3(2.5f, 0.4f, -2f), way.eulerAngles.y);
                yield return Settled();
                yield return Seconds(1f);
                _eye.farClipPlane = 1500f;
                _eye.clearFlags = CameraClearFlags.Skybox;
                _notes.Every = 4;
                Begin("village", _startPosition.y, c =>
                {
                    Vector3 at = _body.transform.position;
                    c.transform.position = at + way * new Vector3(-2.6f, 1.6f, 4.6f);
                    c.transform.LookAt(at + Vector3.up * 0.95f);
                });
                yield return Do((0.8f, s_none), (4f, s_walk), (2f, s_run), (1.2f, s_none));
                End("village");
            }
        }
    }
}
