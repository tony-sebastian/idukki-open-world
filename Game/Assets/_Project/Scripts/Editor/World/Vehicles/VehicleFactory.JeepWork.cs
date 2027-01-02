using System.Collections.Generic;
using Idukki.Editor.Art;
using OpenWorld.Vehicles;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class VehicleFactory
    {
        sealed class JeepWork
        {
            readonly string _gen;
            Dictionary<string, Material> _mats;
            Mesh _wheelMesh;
            Material[] _wheelMats;
            GameObject _car;
            Transform _t;
            GameObject _visual;

            public JeepWork(string gen)
            {
                _gen = gen;
            }

            public GameObject Run()
            {
                MakeBody();
                MakeWheels();
                MakeCockpit();
                return MakeVoice();
            }

            void MakeBody()
            {
                _mats = new Dictionary<string, Material>
                {
                    ["Paint"] = MaterialLibrary.Plain("M_Jeep_Paint", new Color(0.74f, 0.73f, 0.68f), 0.80f, 0.15f),
                    ["Rubber"] = MaterialLibrary.Plain("M_Jeep_Rubber", new Color(0.03f, 0.03f, 0.032f), 0.28f),
                    ["Rim"] = MaterialLibrary.Plain("M_Jeep_Rim", new Color(0.78f, 0.76f, 0.68f), 0.55f, 0.2f),
                    ["Metal"] = MaterialLibrary.Plain("M_Jeep_Chrome", new Color(0.82f, 0.82f, 0.84f), 0.9f, 1f),
                    ["Glass"] = MaterialLibrary.Glass("M_Jeep_Glass", new Color(0.70f, 0.80f, 0.82f, 0.10f)),
                    ["Canvas"] = MaterialLibrary.Plain("M_Jeep_Canvas", new Color(0.085f, 0.085f, 0.08f), 0.22f),
                    ["Seat"] = MaterialLibrary.Plain("M_Jeep_Seat", new Color(0.16f, 0.11f, 0.08f), 0.32f),
                    ["Dark"] = MaterialLibrary.Plain("M_Jeep_DarkTrim", new Color(0.035f, 0.035f, 0.038f), 0.38f, 0.3f),
                    ["Lights"] = MaterialLibrary.Plain(
                        "M_Jeep_Headlight",
                        new Color(0.92f, 0.93f, 0.90f),
                        0.95f,
                        0.1f,
                        new Color(0.25f, 0.24f, 0.20f)
                    ),
                    ["Reverse"] = MaterialLibrary.Plain("M_Jeep_Reverse", new Color(0.88f, 0.88f, 0.86f), 0.85f, 0f, Color.black),
                    ["Amber"] = MaterialLibrary.Plain("M_Jeep_Indicator", new Color(0.95f, 0.50f, 0.05f), 0.85f),
                    ["RedLight"] = MaterialLibrary.Plain("M_Jeep_TailLight", new Color(0.60f, 0.03f, 0.03f), 0.85f, 0f, Color.black),
                    ["Plate"] = MaterialLibrary.Plain("M_Jeep_Plate", new Color(0.90f, 0.90f, 0.86f), 0.4f),
                };
                var bodyModel = MaterialLibrary.Load<GameObject>(Dir + "SM_Vehicle_Jeep_A_Body.fbx");
                var wheelModel = MaterialLibrary.Load<GameObject>(Dir + "SM_Vehicle_Jeep_A_Wheel.fbx");
                Mesh bodyMesh = bodyModel.GetComponentInChildren<MeshFilter>().sharedMesh;
                _wheelMesh = wheelModel.GetComponentInChildren<MeshFilter>().sharedMesh;
                _wheelMats = Resolve(wheelModel);
                Debug.Log($"IDUKKI_JEEP body bounds {bodyMesh.bounds.center} {bodyMesh.bounds.size}, wheel {_wheelMesh.bounds.size}");

                _car = new GameObject("PF_Vehicle_Jeep_A");
                _t = _car.transform;
                var rb = _car.AddComponent<Rigidbody>();
                rb.mass = 1250f;
                rb.linearDamping = 0.03f;
                rb.angularDamping = 0.25f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                _visual = new GameObject("Body");
                _visual.transform.SetParent(_t, false);
                _visual.transform.localPosition = new Vector3(0, -RideHeight, 0);
                _visual.transform.localRotation = Quaternion.Euler(0, 180, 0); // the model is exported with its bonnet towards -Z
                _visual.AddComponent<MeshFilter>().sharedMesh = bodyMesh;
                _visual.AddComponent<MeshRenderer>().sharedMaterials = Resolve(bodyModel);
                // The plainer body for far away; the wheels are light enough as they are.
                Mesh plain = MaterialLibrary
                    .Load<GameObject>(Dir + "SM_Vehicle_Jeep_A_Body_Plain.fbx")
                    .GetComponentInChildren<MeshFilter>()
                    .sharedMesh;
                MakePlainBody(plain);
                HangTheSpare();
                MakeItsShells();
            }

            void MakeItsShells()
            {
                Collider(new Vector3(0, 0.86f, -0.06f), new Vector3(1.66f, 0.66f, 3.45f));
                Collider(new Vector3(0, 1.54f, -0.78f), new Vector3(1.64f, 0.76f, 2.05f));
                BodyShape.Put(
                    _car,
                    _visual.GetComponentsInChildren<MeshFilter>(),
                    "MahindraMajor",
                    VehicleController.JeepIsHeavyAt,
                    new BodyShape.Cut(0.50f - RideHeight, 1.16f - RideHeight, 5, 0.85f)
                );
            }

            void MakePlainBody(Mesh plain)
            {
                var far = new GameObject("BodyPlain");
                far.transform.SetParent(_visual.transform, false);
                far.AddComponent<MeshFilter>().sharedMesh = plain;
                var farDraw = far.AddComponent<MeshRenderer>();
                farDraw.sharedMaterials = Resolve(MaterialLibrary.Load<GameObject>(Dir + "SM_Vehicle_Jeep_A_Body_Plain.fbx"));
                var levels = _visual.AddComponent<LODGroup>();
                levels.fadeMode = LODFadeMode.None;
                levels.SetLODs(
                    new[]
                    {
                        new LOD(0.13f, new Renderer[] { _visual.GetComponent<MeshRenderer>() }),
                        new LOD(0.004f, new Renderer[] { farDraw }),
                    }
                );
                levels.RecalculateBounds();
            }

            void HangTheSpare()
            {
                var spare = new GameObject("SpareWheel");
                spare.transform.SetParent(_visual.transform, false);
                spare.transform.localPosition = new Vector3(-0.206f, 1.031f, 1.883f);
                spare.transform.localRotation = Quaternion.Euler(0, -90, 0);
                spare.AddComponent<MeshFilter>().sharedMesh = _wheelMesh;
                spare.AddComponent<MeshRenderer>().sharedMaterials = _wheelMats;
            }

            void MakeWheels()
            {
                string[] names = { "FL", "FR", "RL", "RR" };
                var colliders = new WheelCollider[4];
                var visuals = new Transform[4];
                for (int i = 0; i < 4; i++)
                {
                    float x = (i % 2 == 0 ? -1 : 1) * HalfTrack;
                    float z = (i < 2 ? 1 : -1) * HalfWheelbase;
                    const float travel = 0.22f;
                    var wgo = new GameObject("WheelCollider_" + names[i]);
                    wgo.transform.SetParent(_t, false);
                    wgo.transform.localPosition = new Vector3(x, AxleHeight - RideHeight + travel * 0.5f, z);
                    var w = wgo.AddComponent<WheelCollider>();
                    w.radius = AxleHeight;
                    w.mass = 22f;
                    w.suspensionDistance = travel;
                    w.forceAppPointDistance = 0.12f;
                    w.wheelDampingRate = 0.4f;
                    w.suspensionSpring = new JointSpring
                    {
                        spring = 30000f,
                        damper = 3200f,
                        targetPosition = 0.5f,
                    };
                    var ff = w.forwardFriction;
                    ff.extremumSlip = 0.35f;
                    ff.extremumValue = 1f;
                    ff.asymptoteSlip = 0.8f;
                    ff.asymptoteValue = 0.65f;
                    ff.stiffness = 1.35f;
                    w.forwardFriction = ff;
                    var sf = w.sidewaysFriction;
                    sf.extremumSlip = 0.22f;
                    sf.extremumValue = 1f;
                    sf.asymptoteSlip = 0.5f;
                    sf.asymptoteValue = 0.72f;
                    sf.stiffness = 1.45f;
                    w.sidewaysFriction = sf;
                    var pivot = new GameObject("Wheel_" + names[i]).transform;
                    pivot.SetParent(_t, false);
                    pivot.localPosition = new Vector3(x, AxleHeight - RideHeight, z);
                    var mesh = new GameObject("Mesh");
                    mesh.transform.SetParent(pivot, false);
                    mesh.transform.localRotation = Quaternion.Euler(0, x > 0 ? 0 : 180, 0); // hub faces outwards
                    mesh.AddComponent<MeshFilter>().sharedMesh = _wheelMesh;
                    mesh.AddComponent<MeshRenderer>().sharedMaterials = _wheelMats;
                    colliders[i] = w;
                    visuals[i] = pivot;
                }
                _car.AddComponent<VehicleInput>();
                _car.AddComponent<VehicleController>().Configure(colliders, visuals);
                _car.GetComponent<VehicleController>().Wheels(2f * HalfWheelbase);
            }

            void MakeCockpit()
            {
                // Steering wheel on the right (India drives on the left): the model's own, on its column, which belongs to the body.
                var column = new GameObject("SteeringColumn");
                column.transform.SetParent(_t, false);
                column.transform.localPosition = new Vector3(0.343f, 1.154f - RideHeight, 0.040f);
                column.transform.localRotation = Quaternion.Euler(32.6f, 0f, 0f);
                if (!AssetDatabase.IsValidFolder(_gen + "/Vehicles"))
                {
                    AssetDatabase.CreateFolder(_gen, "Vehicles");
                }

                var rim = MaterialLibrary.Load<GameObject>(Dir + "SM_Vehicle_Jeep_A_SteeringWheel.fbx");
                var steering = new GameObject("SteeringWheel");
                steering.transform.SetParent(column.transform, false);
                steering.AddComponent<MeshFilter>().sharedMesh = rim.GetComponentInChildren<MeshFilter>().sharedMesh;
                steering.AddComponent<MeshRenderer>().sharedMaterials = Resolve(rim);
                var wheelInHand = steering.AddComponent<SteeringWheel>();
                wheelInHand.Configure(_car.GetComponent<VehicleController>());
                wheelInHand.ConfigureRim(0.186f);
                Gauge(0f, 1.111f, 0.042f, Dial.Reading.Speed);
                Gauge(-0.097f, 1.133f, 0.021f, Dial.Reading.Heat);
                Gauge(0.097f, 1.133f, 0.021f, Dial.Reading.Charge);
                Gauge(-0.0755f, 1.081f, 0.021f, Dial.Reading.Oil);
                Gauge(0.0755f, 1.081f, 0.021f, Dial.Reading.Fuel);
                Plate(_t, "PlateFront", new Vector3(0f, 0.565f - RideHeight, 1.6695f), false, 0.56f, 1);
                Plate(_t, "PlateBack", new Vector3(-0.330f, 0.8045f - RideHeight, -1.8065f), true, 0.27f, 1);
                // 4 cm ahead of where he is sat, as in the auto: set for the old body it was 10 cm behind, inside the new man's collar
                Vector3 eye = new Vector3(0.367f, 0.90f, -0.06f);
                AddMirror(_t, new Vector3(0f, 1.561f - RideHeight, 0.180f), eye, 0.17f, 0.050f, _mats["Dark"]);
                foreach (float side in new[] { 1f, -1f })
                {
                    AddMirror(_t, new Vector3(side * 0.882f, 1.337f - RideHeight, 0.236f), eye, 0.095f, 0.160f, _mats["Dark"]);
                }
                // Right-hand drive: seat, eyes and door on the right.
                _car.AddComponent<VehicleInWater>();
                _car.AddComponent<VehicleCabin>()
                    .Configure(
                        new Vector3(0.367f, 0.22f, -0.18f),
                        new Vector3(0.367f, -0.09f, -0.088f),
                        eye,
                        1.50f,
                        7.5f,
                        1.3f,
                        wheelInHand
                    );
                _car.GetComponent<VehicleCabin>()
                    .ConfigureFeet(new Vector3(0.22f, 0.11f, 0.24f), 10f, new Vector3(0.53f, 0.12f, 0.30f), 32f, 0.583f - RideHeight);
                _car.GetComponent<VehicleCabin>().ConfigurePassenger(new Vector3(-0.41f, -0.09f, -0.10f));
            }

            GameObject MakeVoice()
            {
                // One sound source at the engine; recordings mixed by engine speed (Vehicles/VehicleSoundSampler).
                var voice = new GameObject("Sound");
                voice.transform.SetParent(_car.transform, false);
                voice.transform.localPosition = new Vector3(0f, 0.9f, 1.1f);
                var source = voice.AddComponent<AudioSource>();
                source.outputAudioMixerGroup = Audio.AudioAssets.Group("SFX");
                source.spatialBlend = 0.85f;
                source.rolloffMode = AudioRolloffMode.Logarithmic;
                source.minDistance = 7f;
                source.maxDistance = 260f;
                voice
                    .AddComponent<OpenWorld.Vehicles.VehicleAudio>()
                    .Configure(
                        _car.GetComponent<VehicleController>(),
                        _car.GetComponent<VehicleInput>(),
                        4,
                        Audio.AudioAssets.JeepSounds()
                    );
                VehicleEffects.AddDamage(_car, _visual.GetComponent<MeshFilter>(), 1f, _gen);
                var prefab = PrefabUtility.SaveAsPrefabAsset(_car, _gen + "/Vehicles/PF_Vehicle_Jeep_A.prefab");
                Object.DestroyImmediate(_car);
                return prefab;
            }

            Material[] Resolve(GameObject model)
            {
                var src = model.GetComponentInChildren<MeshRenderer>().sharedMaterials;
                var result = new Material[src.Length];
                for (int i = 0; i < src.Length; i++)
                {
                    result[i] = _mats.TryGetValue(src[i] ? src[i].name : "", out var m) ? m : _mats["Dark"];
                }

                return result;
            }

            void Collider(Vector3 centre, Vector3 size)
            {
                var c = _car.AddComponent<BoxCollider>();
                c.center = centre + Vector3.down * RideHeight;
                c.size = size;
            }

            // The five holes of the Major's own instrument panel, in the middle of the dashboard: speed large, then temperature and charge above, oil and fuel
            // below.
            void Gauge(float across, float up, float radius, Dial.Reading reads) =>
                GaugeFactory.Add(
                    _t,
                    new Vector3(across, up - RideHeight, 0.289f),
                    Vector3.back,
                    radius,
                    true,
                    _car.GetComponent<VehicleController>(),
                    reads == Dial.Reading.Speed ? 120f : 1f,
                    _mats["Plate"],
                    _mats["Dark"],
                    _mats["RedLight"],
                    reads
                );
        }
    }
}
