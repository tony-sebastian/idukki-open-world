using System.Collections.Generic;
using System.Linq;
using Idukki.Editor.Art;
using Idukki.Vehicles;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class BusFactory
    {
        sealed class BusWork
        {
            readonly string _gen;
            readonly string _name;
            readonly Color _paint;
            readonly Color _band;
            readonly Color _stripe;
            readonly string _board;
            Dictionary<string, Material> _mats;
            GameObject _car;
            Transform _t;
            MeshFilter _shell;
            VehicleController _controller;

            public BusWork(string gen, string name, Color paint, Color band, Color stripe, string board)
            {
                _gen = gen;
                _name = name;
                _paint = paint;
                _band = band;
                _stripe = stripe;
                _board = board;
            }

            public GameObject Run()
            {
                MakeMaterials();
                MakeBody();
                MakeWheels();
                MakeCabin();
                return MakeVoice();
            }

            void MakeMaterials()
            {
                if (!AssetDatabase.IsValidFolder(_gen + "/Vehicles"))
                {
                    AssetDatabase.CreateFolder(_gen, "Vehicles");
                }

                _mats = new Dictionary<string, Material>
                {
                    ["Paint"] = MaterialLibrary.Plain("M_Bus_Paint_" + _name, _paint, 0.72f, 0.1f),
                    ["Trim"] = MaterialLibrary.Plain("M_Bus_Trim_" + _name, _band, 0.7f),
                    ["Stripe"] = MaterialLibrary.Plain("M_Bus_Stripe_" + _name, _stripe, 0.7f),
                    ["Rubber"] = MaterialLibrary.Plain("M_Jeep_Rubber", new Color(0.03f, 0.03f, 0.032f), 0.28f),
                    ["Rim"] = MaterialLibrary.Plain("M_Bus_Rim", new Color(0.60f, 0.60f, 0.57f), 0.45f, 0.3f),
                    ["Metal"] = MaterialLibrary.Plain("M_Bus_Steel", new Color(0.58f, 0.59f, 0.61f), 0.7f, 0.9f),
                    ["Glass"] = MaterialLibrary.Glass("M_Jeep_Glass", new Color(0.70f, 0.80f, 0.82f, 0.10f)),
                    ["Seat"] = MaterialLibrary.Plain("M_Bus_Seat", new Color(0.07f, 0.16f, 0.33f), 0.45f),
                    ["Dark"] = MaterialLibrary.Plain("M_Jeep_DarkTrim", new Color(0.035f, 0.035f, 0.038f), 0.38f, 0.3f),
                    ["Floor"] = MaterialLibrary.Plain("M_Bus_Floor", new Color(0.14f, 0.12f, 0.10f), 0.2f),
                    ["Lights"] = MaterialLibrary.Plain(
                        "M_Jeep_Headlight",
                        new Color(0.92f, 0.93f, 0.90f),
                        0.95f,
                        0.1f,
                        new Color(0.25f, 0.24f, 0.20f)
                    ),
                    ["Amber"] = MaterialLibrary.Plain("M_Jeep_Indicator", new Color(0.95f, 0.50f, 0.05f), 0.85f),
                    ["RedLight"] = MaterialLibrary.Plain("M_Jeep_TailLight", new Color(0.60f, 0.03f, 0.03f), 0.85f, 0f, Color.black),
                    ["Plate"] = MaterialLibrary.Plain("M_Auto_Plate", new Color(0.92f, 0.80f, 0.20f), 0.4f),
                    ["Board"] = MaterialLibrary.Plain(
                        "M_Bus_Board_" + _board,
                        MaterialLibrary.Load<Texture2D>(Dir + $"T_Bus_Board_{_board}.png"),
                        0.3f,
                        0.25f
                    ),
                };
                _mats["Board"].SetFloat("_Cull", 0f);
                _mats["Board"].mainTextureScale = new Vector2(-1f, 1f);
                _mats["Board"].mainTextureOffset = new Vector2(1f, 0f);
                EditorUtility.SetDirty(_mats["Board"]);
                _mats["Dial"] = MaterialLibrary.Plain("M_Bus_Dial", new Color(0.90f, 0.90f, 0.87f), 0.6f);
            }

            void MakeBody()
            {
                _car = new GameObject("PF_Vehicle_Bus_" + _name);
                _t = _car.transform;
                var rb = _car.AddComponent<Rigidbody>();
                rb.mass = 8200f;
                rb.linearDamping = 0.03f;
                rb.angularDamping = 0.35f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                _shell = Part("Body", _t, Vector3.down * Ride, 180f);
                Part("Board", _t, Vector3.down * Ride, 180f);
                Box(new Vector3(0f, 1.10f, -0.35f), new Vector3(2.40f, 1.02f, 8.70f));
                Box(new Vector3(0f, 2.33f, -0.38f), new Vector3(2.34f, 1.44f, 8.30f));
            }

            void MakeWheels()
            {
                string[] names = { "FL", "FR", "RL", "RR" };
                var wheels = new WheelCollider[4];
                var seen = new Transform[4];
                for (int i = 0; i < 4; i++)
                {
                    var at = new Vector3(i % 2 == 0 ? -HalfTrack : HalfTrack, Radius - Ride, i < 2 ? HalfBase : -HalfBase);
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
                        spring = 175000f,
                        damper = 19000f,
                        targetPosition = 0.5f,
                    };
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
                    Transform pivot = new GameObject("Wheel_" + names[i]).transform;
                    pivot.SetParent(_t, false);
                    pivot.localPosition = at;
                    Part(i < 2 ? "Wheel" : "WheelRear", pivot, Vector3.zero, i % 2 == 0 ? 180f : 0f);
                    wheels[i] = w;
                    seen[i] = pivot;
                }
                _car.AddComponent<VehicleInput>().enabled = false;
                _controller = _car.AddComponent<VehicleController>();
                _controller.Configure(
                    wheels,
                    seen,
                    "Bus",
                    steered,
                    BackWheels,
                    9000f,
                    44f,
                    new Vector3(0f, -0.10f, -0.15f),
                    0.30f,
                    2f * HalfBase,
                    12
                );
            }

            void MakeCabin()
            {
                // A large, flat wheel on an upright column; the driver sits high behind the windscreen.
                SteeringWheel steering = MakeSteering();
                GaugeFactory.Add(
                    _t,
                    new Vector3(0.70f, 1.50f - Ride, 3.45f),
                    new Vector3(0f, 0.75f, -0.66f),
                    0.055f,
                    true,
                    _controller,
                    80f,
                    _mats["Dial"],
                    _mats["Dark"],
                    _mats["RedLight"]
                );
                var eye = new Vector3(0.70f, 2.13f - Ride, 2.62f);
                foreach ((float side, Dial.Reading reads) in new[] { (-1f, Dial.Reading.Fuel), (1f, Dial.Reading.Heat) })
                {
                    GaugeFactory.Add(
                        _t,
                        new Vector3(0.70f + side * 0.12f, 1.50f - Ride, 3.45f),
                        new Vector3(0f, 0.75f, -0.66f),
                        0.035f,
                        true,
                        _controller,
                        1f,
                        _mats["Dial"],
                        _mats["Dark"],
                        _mats["RedLight"],
                        reads
                    );
                }

                VehicleFactory.AddMirror(_t, new Vector3(1.46f, 1.89f - Ride, 4.08f), eye, 0.18f, 0.30f, _mats["Dark"]);
                VehicleFactory.AddMirror(_t, new Vector3(-1.46f, 1.89f - Ride, 4.08f), eye, 0.18f, 0.30f, _mats["Dark"]);
                _car.AddComponent<VehicleInWater>()
                    .Configure(new Vector3(2.4f, 2.2f, 8.6f), new Vector3(0f, 0.6f, -0.35f), new Vector3(0f, 0.3f, 3.2f), 14f);
                var cabin = _car.AddComponent<VehicleCabin>();
                cabin.Configure(
                    new Vector3(0.70f, 1.75f - Ride, 2.62f),
                    new Vector3(0.70f, 1.03f - Ride, 2.58f),
                    eye,
                    -1.95f,
                    12.5f,
                    2.0f,
                    steering
                );
                cabin.ConfigureFeet(
                    new Vector3(0.56f, Floor + 0.114f - Ride, 3.05f),
                    12f,
                    new Vector3(0.84f, Floor + 0.124f - Ride, 3.10f),
                    30f,
                    Floor - Ride
                );
                cabin.ConfigurePassenger(new Vector3(-0.98f, 1.03f - Ride, 2.0f));
            }

            SteeringWheel MakeSteering()
            {
                Transform column = new GameObject("SteeringColumn").transform;
                column.SetParent(_t, false);
                column.localPosition = new Vector3(0.70f, 1.63f - Ride, 3.13f);
                column.localRotation = Quaternion.Euler(56f, 0f, 0f);
                MeshFilter rim = Part("SteeringWheel", column, Vector3.zero, 0f);
                var steering = rim.gameObject.AddComponent<SteeringWheel>();
                steering.Configure(_controller);
                steering.ConfigureRim(0.24f);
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
                    .AddComponent<Idukki.Audio.VehicleAudio>()
                    .Configure(_controller, _car.GetComponent<VehicleInput>(), 6, Audio.AudioAssets.BusSounds());
                VehicleEffects.AddDamage(_car, _shell, 1f, _gen);
                VehicleShadow.Give(_car, _gen);
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(_car, $"{_gen}/Vehicles/{_car.name}.prefab");
                Object.DestroyImmediate(_car);
                return saved;
            }

            MeshFilter Part(string file, Transform under, Vector3 at, float yaw)
            {
                var model = MaterialLibrary.Load<GameObject>(Dir + "SM_Vehicle_Bus_A_" + file + ".fbx");
                var from = model.GetComponentInChildren<MeshRenderer>().sharedMaterials;
                var go = new GameObject(file);
                go.transform.SetParent(under, false);
                go.transform.localPosition = at;
                go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                var filter = go.AddComponent<MeshFilter>();
                filter.sharedMesh = model.GetComponentInChildren<MeshFilter>().sharedMesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = from.Select(m =>
                        m && _mats.TryGetValue(m.name, out Material mine) ? mine : _mats["Dark"]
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
