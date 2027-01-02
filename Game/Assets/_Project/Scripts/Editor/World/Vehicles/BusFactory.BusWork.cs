using System.Collections.Generic;
using System.Linq;
using Idukki.Editor.Art;
using OpenWorld.Vehicles;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class BusFactory
    {
        sealed class BusWork
        {
            // Nearer than this (of the picture's height) the whole bus; then the one with a third of the triangles.
            const float WholeFrom = 0.34f;
            const float SeenTo = 0.006f;
            const float DriverX = 0.72f;
            const float LeafWidth = 0.41f; // from the front post to where the second leaf of the door hangs
            const float Mass = 10300f; // unladen about 8.8 tonnes (published: chassis 4.3; its body and seats about as much again) and twenty people

            readonly string _gen;
            readonly Kind _kind;
            Dictionary<string, Material> _mats;
            GameObject _car;
            Transform _t;
            static readonly Vector3 s_heavy = new Vector3(0f, -0.05f, -0.30f);
            MeshFilter _shell;
            VehicleController _controller;

            public BusWork(string gen, Kind kind)
            {
                _gen = gen;
                _kind = kind;
            }

            public GameObject Run()
            {
                MakeMaterials();
                MakeBody();
                MakeWheels();
                MakeDoor();
                MakeBoard();
                MakeCabin();
                return MakeVoice();
            }

            void MakeMaterials()
            {
                if (!AssetDatabase.IsValidFolder(_gen + "/Vehicles"))
                {
                    AssetDatabase.CreateFolder(_gen, "Vehicles");
                }

                var livery = MaterialLibrary.Load<Texture2D>($"{Dir}T_Vehicle_StateBus_{_kind.Name}_Livery_Albedo.png");
                Material glass = MaterialLibrary.Glass("M_Jeep_Glass", new Color(0.70f, 0.80f, 0.82f, 0.10f));
                Material lamp = MaterialLibrary.Plain(
                    "M_Jeep_Headlight",
                    new Color(0.92f, 0.93f, 0.90f),
                    0.95f,
                    0.1f,
                    new Color(0.25f, 0.24f, 0.20f)
                );
                Material tail = MaterialLibrary.Plain("M_Jeep_TailLight", new Color(0.60f, 0.03f, 0.03f), 0.85f, 0f, Color.black);
                Material dark = MaterialLibrary.Plain("M_Jeep_DarkTrim", new Color(0.035f, 0.035f, 0.038f), 0.38f, 0.3f);
                Material steel = MaterialLibrary.Plain("M_Bus_Steel", new Color(0.58f, 0.59f, 0.61f), 0.7f, 0.9f);
                _mats = new Dictionary<string, Material>
                {
                    ["Livery"] = MaterialLibrary.Plain("M_Bus_Livery_" + _kind.Name, livery, 0.7f),
                    ["LiveryCut"] = MaterialLibrary.CutOut("M_Bus_LiveryCut_" + _kind.Name, livery, 0.65f),
                    ["Paint"] = MaterialLibrary.Plain("M_Bus_Paint_" + _kind.Name, _kind.Paint, 0.68f),
                    ["PaintDoor"] = MaterialLibrary.Plain("M_Bus_PaintDoor_" + _kind.Name, _kind.Paint, 0.68f),
                    ["Seat"] = Seat(_kind),
                    ["Rim"] = MaterialLibrary.Plain("M_Bus_Rim_" + _kind.Name, _kind.Rim, 0.5f, 0.25f),
                    ["Curtain"] = Curtain(),
                    ["Lining"] = Lining(),
                    ["CabinLight"] = CabinLight(),
                    ["Floor"] = MaterialLibrary.Plain("M_Bus_Floor", new Color(0.14f, 0.13f, 0.12f), 0.2f),
                    ["Rubber"] = MaterialLibrary.Plain("M_Jeep_Rubber", new Color(0.03f, 0.03f, 0.032f), 0.28f),
                    ["Metal"] = steel,
                    ["Mirror"] = steel,
                    ["Glass"] = glass,
                    ["Dark"] = dark,
                    ["Lights"] = lamp,
                    ["LampGlass"] = lamp,
                    ["Amber"] = MaterialLibrary.Plain("M_Jeep_Indicator", new Color(0.95f, 0.50f, 0.05f), 0.85f),
                    ["RedLight"] = tail,
                    ["BrakeLight"] = tail,
                    ["Dial"] = MaterialLibrary.Plain("M_Bus_Dial", new Color(0.90f, 0.90f, 0.87f), 0.6f),
                };
            }

            string Model => _kind == Minnal ? "Minnal" : "Bus";

            void MakeBody()
            {
                _car = new GameObject("PF_Vehicle_Bus_" + _kind.Name);
                _t = _car.transform;
                var rb = _car.AddComponent<Rigidbody>();
                rb.mass = Mass;
                rb.linearDamping = 0.03f;
                rb.angularDamping = 0.35f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                _shell = Part("Body", _t, Vector3.down * Ride, 180f);
                MeshFilter far = Part("Body", _t, Vector3.down * Ride, 180f, "Traffic/", "Traffic");
                far.name = "BodyPlain";
                var levels = _shell.gameObject.AddComponent<LODGroup>();
                levels.fadeMode = LODFadeMode.None;
                levels.SetLODs(
                    new[]
                    {
                        new LOD(WholeFrom, new Renderer[] { _shell.GetComponent<MeshRenderer>() }),
                        new LOD(SeenTo, new Renderer[] { far.GetComponent<MeshRenderer>() }),
                    }
                );
                levels.RecalculateBounds();
                Box(new Vector3(0f, 1.18f, -0.54f), new Vector3(2.48f, 1.12f, 10.66f));
                Box(new Vector3(0f, 2.42f, -0.58f), new Vector3(2.44f, 1.36f, 10.40f));
                BodyShape.Put(
                    _car,
                    _shell.GetComponentsInChildren<MeshFilter>(),
                    Model,
                    s_heavy,
                    new BodyShape.Cut(0.62f - Ride, 1.72f - Ride, 5, 1.27f)
                );
            }

            void MakeDoor()
            {
                MeshFilter door = Part("Door", _t, new Vector3(-1.25f, 0.53f - Ride, 4.333f), 180f);
                MeshFilter second = Part("DoorLeaf", door.transform, Vector3.forward * LeafWidth, 0f);
                door.gameObject.AddComponent<BusDoor>().Configure(_controller, second.transform);
            }

            // Behind the windscreen, high on the door's side, as they all have it: Malayalam and English.
            void MakeBoard()
            {
                var board = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(board.GetComponent<Collider>());
                board.name = "Board";
                board.transform.SetParent(_t, false);
                board.transform.localPosition = new Vector3(-0.55f, 2.72f - Ride, 4.50f);
                board.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                board.transform.localScale = new Vector3(1.20f, 0.16f, 1f);
                var draw = board.GetComponent<MeshRenderer>();
                draw.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                draw.sharedMaterial = MaterialLibrary.Plain(
                    "M_Bus_Board_" + _kind.To,
                    MaterialLibrary.Load<Texture2D>($"{Dir}Boards/T_Bus_Board_{_kind.To}.png"),
                    0.3f,
                    0.25f
                );
            }

            void MakeWheels()
            {
                string[] names = { "FL", "FR", "RL", "RR" };
                var wheels = new WheelCollider[4];
                var seen = new Transform[4];
                for (int i = 0; i < 4; i++)
                {
                    var at = new Vector3(
                        (i % 2 == 0 ? -1f : 1f) * (i < 2 ? HalfTrackFront : HalfTrackBack),
                        Radius - Ride,
                        i < 2 ? HalfBase : -HalfBase
                    );
                    var go = new GameObject("WheelCollider_" + names[i]);
                    go.transform.SetParent(_t, false);
                    go.transform.localPosition = at + Vector3.up * Travel * 0.5f;
                    var w = go.AddComponent<WheelCollider>();
                    w.radius = Radius;
                    w.mass = 90f;
                    w.suspensionDistance = Travel;
                    w.forceAppPointDistance = 0.25f;
                    w.wheelDampingRate = 2f;
                    w.suspensionSpring = new JointSpring
                    {
                        spring = 215000f,
                        damper = 23500f,
                        targetPosition = 0.5f,
                    };
                    Grip(w);
                    Transform pivot = new GameObject("Wheel_" + names[i]).transform;
                    pivot.SetParent(_t, false);
                    pivot.localPosition = at;
                    Part(i < 2 ? "Wheel" : "WheelRear", pivot, Vector3.zero, i % 2 == 0 ? 180f : 0f);
                    wheels[i] = w;
                    seen[i] = pivot;
                }
                _car.AddComponent<VehicleInput>().enabled = false;
                _controller = _car.AddComponent<VehicleController>();
                _controller.Configure(wheels, seen, Model, Steered, BackWheels, 12500f, 38f, s_heavy, 0.30f, 2f * HalfBase, 12);
            }

            static void Grip(WheelCollider w)
            {
                WheelFrictionCurve f = w.forwardFriction;
                WheelFrictionCurve s = w.sidewaysFriction;
                f.extremumSlip = 0.35f;
                f.extremumValue = 1f;
                f.asymptoteSlip = 0.8f;
                f.asymptoteValue = 0.65f;
                f.stiffness = 1.25f;
                s.extremumSlip = 0.22f;
                s.extremumValue = 1f;
                s.asymptoteSlip = 0.5f;
                s.asymptoteValue = 0.72f;
                s.stiffness = 1.35f;
                w.forwardFriction = f;
                w.sidewaysFriction = s;
            }

            void MakeCabin()
            {
                // A large, flat wheel on an upright column; the driver sits high behind the windscreen.
                SteeringWheel steering = MakeSteering();
                var eye = new Vector3(DriverX, 2.18f - Ride, 3.395f);
                Dials();
                foreach (float side in new[] { -1f, 1f })
                {
                    VehicleFactory.AddMirror(_t, new Vector3(side * 1.49f, 2.38f - Ride, 4.745f), eye, 0.19f, 0.34f, _mats["Dark"]);
                }

                _car.AddComponent<VehicleInWater>()
                    .Configure(new Vector3(2.5f, 2.3f, 10.6f), new Vector3(0f, 0.6f, -0.56f), new Vector3(0f, 0.3f, 3.9f), 5f);
                var cabin = _car.AddComponent<VehicleCabin>();
                cabin.Configure(
                    new Vector3(DriverX, 1.80f - Ride, 3.43f),
                    new Vector3(DriverX, 1.07f - Ride, 3.41f),
                    eye,
                    -2.0f,
                    14.5f,
                    2.2f,
                    steering
                );
                cabin.ConfigureFeet(
                    new Vector3(DriverX - 0.14f, Floor + 0.114f - Ride, 3.84f),
                    12f,
                    new Vector3(DriverX + 0.14f, Floor + 0.124f - Ride, 3.90f),
                    30f,
                    Floor - Ride
                );
                cabin.ConfigurePassenger(new Vector3(-0.98f, 1.07f - Ride, 2.07f));
            }

            void Dials()
            {
                foreach (
                    (float side, float size, float most, Dial.Reading reads) in new[]
                    {
                        (0f, 0.055f, 80f, Dial.Reading.Speed),
                        (-0.13f, 0.035f, 1f, Dial.Reading.Fuel),
                        (0.13f, 0.035f, 1f, Dial.Reading.Heat),
                    }
                )
                {
                    GaugeFactory.Add(
                        _t,
                        new Vector3(DriverX + side, 1.775f - Ride, 4.235f),
                        new Vector3(0f, 0.75f, -0.66f),
                        size,
                        true,
                        _controller,
                        most,
                        _mats["Dial"],
                        _mats["Dark"],
                        _mats["RedLight"],
                        reads
                    );
                }
            }

            SteeringWheel MakeSteering()
            {
                Transform column = new GameObject("SteeringColumn").transform;
                column.SetParent(_t, false);
                column.localPosition = new Vector3(DriverX, 1.86f - Ride, 3.995f);
                column.localRotation = Quaternion.Euler(60f, 0f, 0f);
                MeshFilter rim = Part("SteeringWheel", column, Vector3.zero, 0f);
                var steering = rim.gameObject.AddComponent<SteeringWheel>();
                steering.Configure(_controller);
                steering.ConfigureRim(0.25f);
                return steering;
            }

            GameObject MakeVoice()
            {
                var voice = new GameObject("Sound");
                voice.transform.SetParent(_t, false);
                voice.transform.localPosition = new Vector3(0f, 0.3f, 3.0f);
                var source = voice.AddComponent<AudioSource>();
                source.outputAudioMixerGroup = Audio.AudioAssets.Group("SFX");
                source.spatialBlend = 0.85f;
                source.rolloffMode = AudioRolloffMode.Logarithmic;
                source.minDistance = 8f;
                source.maxDistance = 320f;
                voice
                    .AddComponent<OpenWorld.Vehicles.VehicleAudio>()
                    .Configure(_controller, _car.GetComponent<VehicleInput>(), 6, Audio.AudioAssets.BusSounds());
                VehicleEffects.AddDamage(_car, _shell, 1f, _gen);
                VehicleShadow.Give(_car, _gen);
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(_car, $"{_gen}/Vehicles/{_car.name}.prefab");
                Object.DestroyImmediate(_car);
                return saved;
            }

            MeshFilter Part(string file, Transform under, Vector3 at, float yaw, string folder = "", string of = "")
            {
                var model = MaterialLibrary.Load<GameObject>($"{Dir}{folder}SM_Vehicle_StateBus_{_kind.Name}{of}_{file}.fbx");
                var from = model.GetComponentInChildren<MeshRenderer>().sharedMaterials;
                var go = new GameObject(file);
                go.transform.SetParent(under, false);
                go.transform.localPosition = at;
                go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                var filter = go.AddComponent<MeshFilter>();
                filter.sharedMesh = model.GetComponentInChildren<MeshFilter>().sharedMesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = from.Select(m =>
                        m
                        && _mats.TryGetValue(
                            file.StartsWith("Door", System.StringComparison.Ordinal) && m.name == "Paint" ? "PaintDoor" : m.name,
                            out Material mine
                        )
                            ? mine
                            : _mats["Dark"]
                    )
                    .ToArray();
                return filter;
            }

            void Box(Vector3 centre, Vector3 size)
            {
                var c = _car.AddComponent<BoxCollider>();
                c.center = centre + Vector3.down * Ride;
                c.size = size;
            }
        }
    }
}
