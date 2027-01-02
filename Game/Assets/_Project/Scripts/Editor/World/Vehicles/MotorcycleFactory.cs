using System.Collections.Generic;
using System.Linq;
using Idukki.Editor.Art;
using OpenWorld.Vehicles;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Assembles the motorcycle (Tools/threejs/models/motorcycle.js): the same vehicle code as the jeep on two wheels, with what holds it up in
    /// <see cref="TwoWheels"/>. Measures from the model, figures from VehicleSpec.Bullet350.
    /// </summary>
    public static class MotorcycleFactory
    {
        public const string Prefab = "/Vehicles/PF_Vehicle_Motorcycle_A.prefab";

        const string Dir = "Assets/_Project/Art/Vehicles/Motorcycle/";
        const string Model = "SM_Vehicle_Motorcycle_A";
        const float Ride = 0.45f; // the prefab's origin over the ground at rest
        const float Radius = 0.325f;
        const float HalfBase = 0.685f;
        const float Travel = 0.11f;
        const float Rake = 27f; // degrees
        const float Cushion = 0.816f;
        const float FootBall = 0.025f; // radius, metres

        static readonly Vector3 s_head = new Vector3(0f, 0.9f - Ride, 0.33f);
        static readonly Vector3 s_standHinge = new Vector3(-0.07f, 0.262f - Ride, -0.055f);

        static readonly int[] s_steered = { 0 };
        static readonly int[] s_driven = { 1 };

        public static GameObject Create(string gen) => new Work(gen).Run();

        sealed class Work
        {
            readonly string _gen;
            readonly Dictionary<string, Material> _mats = new Dictionary<string, Material>();
            GameObject _it;
            Transform _t;
            MeshFilter _shell;
            WheelCollider _front;
            WheelCollider _back;
            VehicleController _controller;
            SteeringWheel _bar;

            public Work(string gen) => _gen = gen;

            public GameObject Run()
            {
                MakeMaterials();
                MakeBody();
                MakeWheels();
                MakeFront();
                MakeRider();
                return Finish();
            }

            void MakeMaterials()
            {
                var sheet = MaterialLibrary.Load<Texture2D>(Dir + "T_Vehicle_Motorcycle_A_Livery_Albedo.png");
                _mats["Paint"] = MaterialLibrary.Plain("M_Moto_Paint", new Color(0.012f, 0.012f, 0.014f), 0.86f, 0.1f);
                _mats["Stripe"] = MaterialLibrary.Plain("M_Moto_Gold", new Color(0.78f, 0.60f, 0.23f), 0.65f, 0.5f);
                _mats["Rubber"] = MaterialLibrary.Plain("M_Moto_Rubber", new Color(0.03f, 0.03f, 0.032f), 0.24f);
                _mats["Rim"] = MaterialLibrary.Plain("M_Moto_Chrome", new Color(0.80f, 0.81f, 0.83f), 0.90f, 1f);
                _mats["Metal"] = MaterialLibrary.Plain("M_Moto_Alloy", new Color(0.60f, 0.61f, 0.62f), 0.66f, 0.85f);
                _mats["Dark"] = MaterialLibrary.Plain("M_Moto_Dark", new Color(0.03f, 0.03f, 0.033f), 0.42f, 0.2f);
                _mats["Seat"] = MaterialLibrary.Plain("M_Moto_Seat", new Color(0.022f, 0.022f, 0.024f), 0.45f);
                _mats["Lights"] = MaterialLibrary.Plain(
                    "M_Moto_Headlight",
                    new Color(0.92f, 0.93f, 0.90f),
                    0.95f,
                    0.1f,
                    new Color(0.25f, 0.24f, 0.20f)
                );
                _mats["Amber"] = MaterialLibrary.Plain("M_Moto_Indicator", new Color(0.95f, 0.50f, 0.05f), 0.85f);
                _mats["RedLight"] = MaterialLibrary.Plain("M_Moto_TailLight", new Color(0.60f, 0.03f, 0.03f), 0.85f, 0f, Color.black);
                _mats["Mirror"] = MaterialLibrary.Plain("M_Moto_Mirror", new Color(0.62f, 0.68f, 0.72f), 0.97f, 1f);
                _mats["Livery"] = MaterialLibrary.Plain("M_Moto_Dial", sheet, 0.5f);
            }

            void MakeBody()
            {
                _it = new GameObject("PF_Vehicle_Motorcycle_A");
                _t = _it.transform;
                var rb = _it.AddComponent<Rigidbody>();
                rb.linearDamping = 0.03f;
                rb.angularDamping = 0.4f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                _shell = Part("Body", _t, Vector3.down * Ride);
                Box(new Vector3(0f, 0.58f, -0.10f), new Vector3(0.30f, 0.56f, 1.30f));
                Bar(new Vector3(0f, 1.00f, 0.28f));
                End(HalfBase, "front wheel");
                End(-HalfBase, "back wheel");
                Part("Kick", _t, new Vector3(0.105f, 0.405f - Ride, -0.155f));
            }

            void Box(Vector3 centre, Vector3 size)
            {
                var c = _it.AddComponent<BoxCollider>();
                c.center = centre + Vector3.down * Ride;
                c.size = size;
                c.sharedMaterial = BodyShape.Metal();
            }

            // Round at its ends, as grips and hands are: it slides off a corner.
            void Bar(Vector3 centre)
            {
                var c = _it.AddComponent<CapsuleCollider>();
                c.direction = 0;
                c.center = centre + Vector3.down * Ride;
                c.radius = 0.13f;
                c.height = 0.62f;
                c.sharedMaterial = BodyShape.Metal();
            }

            void End(float z, string name) =>
                BodyShape.Disc(_it, new Vector3(0f, Radius - Ride, z), Radius + 0.01f, 0.06f, 0.34f - Ride, name);

            void MakeWheels()
            {
                _front = Wheel("F", HalfBase, 11000f);
                _back = Wheel("R", -HalfBase, 15500f);
                Transform seen = Pivot("Wheel_R", _t, new Vector3(0f, Radius - Ride, -HalfBase));
                Part("WheelRear", seen, Vector3.zero);
                Transform front = Pivot("Wheel_F", _t, new Vector3(0f, Radius - Ride, HalfBase)); // the one that is seen hangs in the fork
                _it.AddComponent<VehicleInput>().enabled = false;
                _controller = _it.AddComponent<VehicleController>();
                _controller.Configure(
                    new[] { _front, _back },
                    new[] { front, seen },
                    "Bullet350",
                    s_steered,
                    s_driven,
                    260f,
                    36f,
                    new Vector3(0f, 0.08f, -0.06f),
                    0.72f,
                    2f * HalfBase,
                    16
                );
            }

            WheelCollider Wheel(string name, float z, float spring)
            {
                Transform at = Pivot("WheelCollider_" + name, _t, new Vector3(0f, Radius - Ride + Travel * 0.5f, z));
                var w = at.gameObject.AddComponent<WheelCollider>();
                w.radius = Radius;
                w.mass = 14f;
                w.suspensionDistance = Travel;
                w.forceAppPointDistance = 0f;
                w.wheelDampingRate = 0.3f;
                w.suspensionSpring = new JointSpring
                {
                    spring = spring,
                    damper = spring * 0.085f,
                    targetPosition = 0.5f,
                };
                WheelFrictionCurve along = w.forwardFriction;
                along.stiffness = 1.35f;
                w.forwardFriction = along;
                WheelFrictionCurve across = w.sidewaysFriction;
                across.stiffness = 1.9f; // a tyre that leans holds by its shape too
                w.sidewaysFriction = across;
                return w;
            }

            void MakeFront()
            {
                Quaternion tilt = Quaternion.Euler(-Rake, 0f, 0f);
                Transform head = Pivot("Handlebar", _t, s_head);
                Part("Steering", Pivot("Tilted", head, Vector3.zero, tilt), Vector3.zero);
                Transform legs = Pivot("Legs", head, Vector3.zero, tilt);
                Part("Legs", legs, Vector3.zero);
                Vector3 axle = new Vector3(0f, Radius - Ride, HalfBase) - s_head;
                Transform wheel = Pivot("Wheel", legs, Quaternion.Inverse(tilt) * axle, Quaternion.Inverse(tilt));
                Part("Wheel", wheel, Vector3.zero);
                Transform stand = Pivot("Stand", _t, s_standHinge);
                stand.localScale = new Vector3(1.65f, 0.93f, 1f); // so long that the machine leans on it, and so wide that its springs do not lift it over
                Part("Stand", stand, Vector3.zero);
                _bar = head.gameObject.AddComponent<SteeringWheel>();
                _bar.ConfigureHandlebar(_controller, new Vector3(0.35f, 0.184f, -0.177f), tilt * Vector3.up); // the wrist, behind the middle of the grip
                _it.AddComponent<TwoWheels>().Configure(_front, legs, wheel, stand, StandFoot(stand));
            }

            // The foot of the stand: where its shape reaches lowest, a small ball that the machine rests on.
            SphereCollider StandFoot(Transform stand)
            {
                var shape = stand.GetComponentInChildren<MeshFilter>();
                Vector3 lowest = shape
                    .sharedMesh.vertices.Select(v => stand.parent.InverseTransformPoint(shape.transform.TransformPoint(v)))
                    .OrderBy(v => v.y - Mathf.Abs(v.x) * 0.1f)
                    .First();
                Transform foot = Pivot("StandFoot", stand.parent, lowest + Vector3.up * FootBall);
                var ball = foot.gameObject.AddComponent<SphereCollider>();
                ball.radius = FootBall;
                var grip = new PhysicsMaterial("Stand") { dynamicFriction = 1f, staticFriction = 1f };
                AssetDatabase.CreateAsset(grip, _gen + "/Vehicles/PM_Stand.physicsMaterial");
                ball.sharedMaterial = grip;
                Debug.Log($"IDUKKI_STAND foot {lowest}, leans {Mathf.Atan2(lowest.y + Ride, -lowest.x) * Mathf.Rad2Deg:0.0} degrees on it");
                return ball;
            }

            void MakeRider()
            {
                _it.AddComponent<VehicleInWater>()
                    .Configure(new Vector3(0.7f, 0.7f, 2f), new Vector3(0f, 0.1f, 0f), new Vector3(0f, 0.15f, 0f), 0.8f);
                var cabin = _it.AddComponent<VehicleCabin>();
                cabin.Configure(
                    new Vector3(0f, Cushion + 0.32f - Ride, -0.33f),
                    new Vector3(0f, Cushion - 0.41f - Ride, -0.235f),
                    new Vector3(0f, Cushion + 0.70f - Ride, -0.24f),
                    -0.75f,
                    4.6f,
                    1.05f,
                    _bar
                );
                cabin.ConfigureFeet(
                    new Vector3(-0.205f, 0.405f - Ride, -0.07f),
                    2f,
                    new Vector3(0.205f, 0.405f - Ride, -0.07f),
                    2f,
                    0.285f - Ride
                );
                cabin.ConfigureAstride(13f);
                cabin.ConfigurePassenger(new Vector3(0f, 0.896f - 0.41f - Ride, -0.72f));
                // The needle; its face is drawn on the model.
                GaugeFactory.Add(
                    _bar.transform,
                    new Vector3(0f, 1.0235f - Ride, 0.375f) - s_head,
                    new Vector3(0f, Mathf.Cos(0.36f), -Mathf.Sin(0.36f)),
                    0.0445f,
                    false,
                    _controller,
                    160f,
                    _mats["Livery"],
                    _mats["Dark"],
                    _mats["RedLight"]
                );
            }

            GameObject Finish()
            {
                Transform voice = Pivot("Sound", _t, new Vector3(0f, 0.45f - Ride, 0f));
                var source = voice.gameObject.AddComponent<AudioSource>();
                source.outputAudioMixerGroup = Audio.AudioAssets.Group("SFX");
                source.spatialBlend = 0.85f;
                source.rolloffMode = AudioRolloffMode.Logarithmic;
                source.minDistance = 5f;
                source.maxDistance = 220f;
                voice
                    .gameObject.AddComponent<OpenWorld.Vehicles.VehicleAudio>()
                    .Configure(_controller, _it.GetComponent<VehicleInput>(), 1, Audio.AudioAssets.BulletSounds());
                VehicleEffects.AddDamage(_it, _shell, 0f, _gen);
                VehicleShadow.Give(_it, _gen);
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(_it, _gen + Prefab);
                Object.DestroyImmediate(_it);
                return saved;
            }

            static Transform Pivot(string name, Transform under, Vector3 at, Quaternion? turned = null)
            {
                Transform p = new GameObject(name).transform;
                p.SetParent(under, false);
                p.SetLocalPositionAndRotation(at, turned ?? Quaternion.identity);
                return p;
            }

            MeshFilter Part(string file, Transform under, Vector3 at)
            {
                var model = MaterialLibrary.Load<GameObject>($"{Dir}{Model}_{file}.fbx");
                Material[] from = model.GetComponentInChildren<MeshRenderer>().sharedMaterials;
                Transform p = Pivot(file, under, at, Quaternion.Euler(0f, 180f, 0f)); // the model's front looks to -Z
                var filter = p.gameObject.AddComponent<MeshFilter>();
                filter.sharedMesh = model.GetComponentInChildren<MeshFilter>().sharedMesh;
                p.gameObject.AddComponent<MeshRenderer>().sharedMaterials = from.Select(m =>
                        m && _mats.TryGetValue(m.name, out Material mine) ? mine : _mats["Dark"]
                    )
                    .ToArray();
                return filter;
            }
        }
    }
}
