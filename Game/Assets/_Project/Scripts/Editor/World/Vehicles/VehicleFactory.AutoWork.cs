using System.Collections.Generic;
using Idukki.Editor.Art;
using OpenWorld.Vehicles;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class VehicleFactory
    {
        sealed class AutoWork
        {
            const float radius = 0.205f;
            const float ride = 0.40f;
            const float halfTrack = 0.575f;
            const float halfBase = 1.0f;
            const float travel = 0.12f; // ride = body origin above the ground at rest
            readonly string _gen;
            Dictionary<string, Material> _mats;
            (Mesh mesh, Material[] materials) _wheelPart;
            (Mesh mesh, Material[] materials) _forkPart;
            (Mesh mesh, Material[] materials) _barPart;
            GameObject _car;
            Transform _t;
            static readonly Vector3 s_heavy = new Vector3(0f, -0.08f, -0.30f);
            GameObject _shell;
            WheelCollider[] _colliders;
            Transform[] _visuals;
            VehicleController _controller;
            SteeringWheel _bar;

            public AutoWork(string gen)
            {
                _gen = gen;
            }

            public GameObject Run()
            {
                MakeBody();
                MakeWheels();
                MakeSteering();
                MakeCabin();
                return MakeVoice();
            }

            void MakeBody()
            {
                _mats = new Dictionary<string, Material>
                {
                    ["Paint"] = MaterialLibrary.Plain("M_Auto_Paint", new Color(0.018f, 0.018f, 0.02f), 0.82f, 0.2f),
                    ["Yellow"] = MaterialLibrary.Plain("M_Auto_Yellow", new Color(0.93f, 0.76f, 0.28f), 0.7f, 0.1f),
                    ["Rubber"] = MaterialLibrary.Plain("M_Auto_Rubber", new Color(0.03f, 0.03f, 0.032f), 0.28f),
                    ["Rim"] = MaterialLibrary.Plain("M_Auto_Rim", new Color(0.62f, 0.62f, 0.60f), 0.5f, 0.3f),
                    ["Metal"] = MaterialLibrary.Plain("M_Auto_Chrome", new Color(0.82f, 0.82f, 0.84f), 0.9f, 1f),
                    ["Glass"] = MaterialLibrary.Glass("M_Auto_Glass", new Color(0.70f, 0.80f, 0.82f, 0.10f)),
                    ["Canvas"] = MaterialLibrary.Plain("M_Auto_Canvas", new Color(0.05f, 0.05f, 0.048f), 0.2f),
                    ["Seat"] = MaterialLibrary.Plain("M_Auto_Seat", new Color(0.13f, 0.09f, 0.065f), 0.34f),
                    ["Dark"] = MaterialLibrary.Plain("M_Auto_DarkTrim", new Color(0.035f, 0.035f, 0.038f), 0.38f, 0.3f),
                    ["Lights"] = MaterialLibrary.Plain(
                        "M_Auto_Headlight",
                        new Color(0.92f, 0.93f, 0.90f),
                        0.95f,
                        0.1f,
                        new Color(0.25f, 0.24f, 0.20f)
                    ),
                    ["Amber"] = MaterialLibrary.Plain("M_Auto_Indicator", new Color(0.95f, 0.50f, 0.05f), 0.85f),
                    ["RedLight"] = MaterialLibrary.Plain("M_Auto_TailLight", new Color(0.60f, 0.03f, 0.03f), 0.85f, 0f, Color.black),
                    ["Plate"] = MaterialLibrary.Plain("M_Auto_Plate", new Color(0.92f, 0.80f, 0.20f), 0.4f), // yellow plate: a hired vehicle
                    ["Dial"] = MaterialLibrary.Plain("M_Auto_Dial", new Color(0.86f, 0.86f, 0.82f), 0.45f),
                };
                var bodyPart = Part("SM_Vehicle_Auto_A_Body");
                _wheelPart = Part("SM_Vehicle_Auto_A_Wheel");
                _forkPart = Part("SM_Vehicle_Auto_A_Fork");
                _barPart = Part("SM_Vehicle_Auto_A_Handlebar");
                Debug.Log(
                    $"IDUKKI_AUTO body bounds {bodyPart.mesh.bounds.center} {bodyPart.mesh.bounds.size}, wheel {_wheelPart.mesh.bounds.size}"
                );

                _car = new GameObject("PF_Vehicle_Auto_A");
                _t = _car.transform;
                var rb = _car.AddComponent<Rigidbody>();
                rb.mass = 437f;
                rb.linearDamping = 0.03f;
                rb.angularDamping = 0.3f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                _shell = Show("Body", _t, new Vector3(0f, -ride, 0f), bodyPart);
                PlainFarOff(_shell, Part("SM_Vehicle_Auto_A_Body_Plain"));
                Collider(new Vector3(0f, 0.64f, -0.10f), new Vector3(1.26f, 0.62f, 2.50f));
                Collider(new Vector3(0f, 1.38f, -0.22f), new Vector3(1.22f, 0.56f, 2.05f));
                BodyShape.Put(
                    _car,
                    _shell.GetComponentsInChildren<MeshFilter>(),
                    "BajajRE",
                    s_heavy,
                    new BodyShape.Cut(0.33f - ride, 0.95f - ride, 4, 0.67f)
                );
            }

            void MakeWheels()
            {
                Vector3[] at =
                {
                    new Vector3(0f, 0f, halfBase),
                    new Vector3(-halfTrack, 0f, -halfBase),
                    new Vector3(halfTrack, 0f, -halfBase),
                };
                string[] names = { "F", "RL", "RR" };
                _colliders = new WheelCollider[3];
                _visuals = new Transform[3];
                for (int i = 0; i < 3; i++)
                {
                    var wgo = new GameObject("WheelCollider_" + names[i]);
                    wgo.transform.SetParent(_t, false);
                    wgo.transform.localPosition = at[i] + new Vector3(0f, radius - ride + travel * 0.5f, 0f);
                    var w = wgo.AddComponent<WheelCollider>();
                    w.radius = radius;
                    w.mass = 10f;
                    w.suspensionDistance = travel;
                    w.forceAppPointDistance = 0.06f;
                    w.wheelDampingRate = 0.3f;
                    w.suspensionSpring = new JointSpring
                    {
                        spring = 24000f,
                        damper = 2100f,
                        targetPosition = 0.5f,
                    };
                    var ff = w.forwardFriction;
                    ff.extremumSlip = 0.35f;
                    ff.extremumValue = 1f;
                    ff.asymptoteSlip = 0.8f;
                    ff.asymptoteValue = 0.65f;
                    ff.stiffness = 1.25f;
                    w.forwardFriction = ff;
                    var sf = w.sidewaysFriction;
                    sf.extremumSlip = 0.22f;
                    sf.extremumValue = 1f;
                    sf.asymptoteSlip = 0.5f;
                    sf.asymptoteValue = 0.72f;
                    sf.stiffness = 1.3f;
                    w.sidewaysFriction = sf;
                    var pivot = new GameObject("Wheel_" + names[i]).transform;
                    pivot.SetParent(_t, false);
                    pivot.localPosition = at[i] + new Vector3(0f, radius - ride, 0f);
                    Show("Mesh", pivot, Vector3.zero, _wheelPart, at[i].x < 0f ? 180f : 0f); // hub faces outwards
                    _colliders[i] = w;
                    _visuals[i] = pivot;
                }
            }

            void MakeSteering()
            {
                _car.AddComponent<VehicleInput>().enabled = false; // nobody at the controls
                _controller = _car.AddComponent<VehicleController>();
                // Lock 42 degrees gives the published 2.88 m turning radius on a 2 m wheelbase. A three-wheeler tips before it slides, so the
                // driver's lock is held to what 0.42 g of sideways acceleration allows at the speed it is doing.
                _controller.Configure(
                    _colliders,
                    _visuals,
                    "BajajRE",
                    steered,
                    AutoBackWheels,
                    450f,
                    42f,
                    s_heavy,
                    0.42f,
                    2f * halfBase,
                    16
                );
                // The fork and mudguard turn with the front wheel; the handlebar turns with them, one for one, and carries the driver's hands.
                var forkPivot = new GameObject("Fork");
                forkPivot.transform.SetParent(_t, false);
                forkPivot.transform.localPosition = new Vector3(0f, radius - ride, halfBase);
                Show("Mesh", forkPivot.transform, Vector3.zero, _forkPart);
                forkPivot.AddComponent<SteeringWheel>().ConfigureHandlebar(_controller, Vector3.zero);
                var barPivot = new GameObject("Handlebar");
                barPivot.transform.SetParent(_t, false);
                barPivot.transform.localPosition = new Vector3(0f, 1.02f - ride, 0.56f);
                Show("Mesh", barPivot.transform, Vector3.zero, _barPart);
                _bar = barPivot.AddComponent<SteeringWheel>();
                _bar.ConfigureHandlebar(_controller, new Vector3(0.345f, 0.028f, -0.182f)); // the wrist: a palm's length behind the middle of the grip
                // The driver sits in the middle and can step out either side.
                // The speedometer's needle, on the face modelled into the handlebar's pod.
                GaugeFactory.Add(
                    barPivot.transform,
                    new Vector3(0f, 0.058f, -0.040f),
                    new Vector3(0f, 0.45f, -0.89f),
                    0.036f,
                    false,
                    _controller,
                    80f,
                    _mats["Dial"],
                    _mats["Dark"],
                    _mats["RedLight"]
                );
            }

            void MakeCabin()
            {
                AddMirror(_t, new Vector3(0.56f, 0.74f, 0.74f), new Vector3(0f, 0.83f, 0.12f), 0.12f, 0.085f, _mats["Dark"]);
                AddMirror(_t, new Vector3(-0.56f, 0.74f, 0.74f), new Vector3(0f, 0.83f, 0.12f), 0.12f, 0.085f, _mats["Dark"]);
                // The driver sits well forward on the bench, close to the bars, as auto drivers do: arms bent, not stretched.
                _car.AddComponent<VehicleInWater>()
                    .Configure(new Vector3(1.2f, 0.6f, 2.3f), new Vector3(0f, -0.1f, -0.1f), new Vector3(0f, -0.05f, -0.95f), 1.5f);
                _car.AddComponent<VehicleCabin>()
                    .Configure(
                        new Vector3(0f, 0.30f, 0.08f),
                        new Vector3(0f, -0.16f, 0.08f),
                        new Vector3(0f, 0.83f, 0.12f),
                        1.0f,
                        5.6f,
                        1.15f,
                        _bar
                    );
                // His ankles as he sits: 11.4 cm above the floor plate, which is his own ankle (10.1 cm) on a chappal's sole (1.3 cm). Set lower, as for
                // the first man, his toes lie in the plate.
                _car.GetComponent<VehicleCabin>()
                    .ConfigureFeet(new Vector3(-0.17f, 0.046f, 0.40f), 0f, new Vector3(0.17f, 0.046f, 0.40f), 8f, 0.332f - ride);
                _car.GetComponent<VehicleCabin>().ConfigurePassenger(new Vector3(-0.29f, -0.18f, -0.70f));
            }

            GameObject MakeVoice()
            {
                // One sound source at the engine, under the back seat: a single cylinder.
                var voice = new GameObject("Sound");
                voice.transform.SetParent(_t, false);
                voice.transform.localPosition = new Vector3(0f, 0.2f, -1.0f);
                var source = voice.AddComponent<AudioSource>();
                source.outputAudioMixerGroup = Audio.AudioAssets.Group("SFX");
                source.spatialBlend = 0.85f;
                source.rolloffMode = AudioRolloffMode.Logarithmic;
                source.minDistance = 5f;
                source.maxDistance = 200f;
                voice
                    .AddComponent<OpenWorld.Vehicles.VehicleAudio>()
                    .Configure(_controller, _car.GetComponent<VehicleInput>(), 1, Audio.AudioAssets.AutoSounds());
                VehicleEffects.AddDamage(_car, _shell.GetComponent<MeshFilter>(), -1f, _gen);
                VehicleShadow.Give(_car, _gen);
                var prefab = PrefabUtility.SaveAsPrefabAsset(_car, _gen + "/Vehicles/PF_Vehicle_Auto_A.prefab");
                Object.DestroyImmediate(_car);
                return prefab;
            }

            (Mesh mesh, Material[] materials) Part(string file)
            {
                var model = MaterialLibrary.Load<GameObject>(AutoDir + file + ".fbx");
                var src = model.GetComponentInChildren<MeshRenderer>().sharedMaterials;
                var result = new Material[src.Length];
                for (int i = 0; i < src.Length; i++)
                {
                    result[i] = _mats.TryGetValue(src[i] ? src[i].name : "", out var m) ? m : _mats["Dark"];
                }

                return (model.GetComponentInChildren<MeshFilter>().sharedMesh, result);
            }

            static GameObject Show(string name, Transform parent, Vector3 at, (Mesh mesh, Material[] materials) part, float turn = 180f)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = at;
                go.transform.localRotation = Quaternion.Euler(0f, turn, 0f); // the model's nose points to -Z
                go.AddComponent<MeshFilter>().sharedMesh = part.mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = part.materials;
                return go;
            }

            // Its body with a fifth of the triangles from some twenty metres on; Unity makes no simpler shapes of this one by itself.
            static void PlainFarOff(GameObject body, (Mesh mesh, Material[] materials) plain)
            {
                GameObject far = Show("BodyPlain", body.transform, Vector3.zero, plain, 0f);
                LODGroup levels = body.AddComponent<LODGroup>();
                levels.fadeMode = LODFadeMode.None;
                levels.SetLODs(
                    new[]
                    {
                        new LOD(0.13f, new Renderer[] { body.GetComponent<MeshRenderer>() }),
                        new LOD(0.004f, new Renderer[] { far.GetComponent<MeshRenderer>() }),
                    }
                );
                levels.RecalculateBounds();
            }

            void Collider(Vector3 centre, Vector3 size)
            {
                var c = _car.AddComponent<BoxCollider>();
                c.center = centre + Vector3.down * ride;
                c.size = size;
            }
        }
    }
}
