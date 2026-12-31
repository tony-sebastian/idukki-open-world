using System.Collections.Generic;
using Idukki.Editor.Art;
using Idukki.Vehicles;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>Assembles the drivable jeep prefab from the Mahindra Major model (Tools/blender/convert_major.py).</summary>
    public static class VehicleFactory
    {
        static readonly int[] AutoBackWheels = { 1, 2 };

        const string Dir = "Assets/_Project/Art/Vehicles/Jeep/";
        const float AxleHeight = 0.36f;
        const float HalfTrack = 0.737f;
        const float HalfWheelbase = 1.1555f;
        const float RideHeight = 0.57f; // model metres; RideHeight = body origin above ground at rest

        /// <summary>A mirror in its frame, set for the driver's eye: it looks half way between him and straight back.</summary>
        internal static void AddMirror(Transform car, Vector3 at, Vector3 eye, float across, float high, Material frame)
        {
            var root = new GameObject("Mirror");
            root.transform.SetParent(car, false);
            root.transform.localPosition = at;
            Vector3 back = new Vector3(0f, -0.03f, -1f).normalized;
            Vector3 toEye = (eye - at).normalized;
            root.transform.localRotation = Quaternion.LookRotation(-(back + toEye).normalized, Vector3.up); // its face looks along -Z, like every quad
            var shell = new GameObject("Frame");
            shell.transform.SetParent(root.transform, false);
            shell.transform.localPosition = new Vector3(0f, 0f, 0.012f);
            shell.transform.localScale = new Vector3(across + 0.014f, high + 0.014f, 0.022f);
            shell.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            shell.AddComponent<MeshRenderer>().sharedMaterial = frame;
            var glass = new GameObject("Glass");
            glass.transform.SetParent(root.transform, false);
            glass.transform.localScale = new Vector3(across, high, 1f);
            glass.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var draw = glass.AddComponent<MeshRenderer>();
            draw.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "M_Mirror_Glass" };
            m.SetColor("_BaseColor", new Color(0.45f, 0.52f, 0.58f));
            draw.sharedMaterial = MaterialLibrary.Save(m, "M_Mirror_Glass");
            root.AddComponent<Mirror>().Configure(draw, across, high);
        }

        /// <summary>The writing on a number plate, on a sheet just in front of the plate itself. The numbers are of a series that is never given out
        /// (Tools/assets/make_dial_numbers.py).</summary>
        static void Plate(Transform car, string name, Vector3 at, bool behind, float across, int number)
        {
            var go = new GameObject(name);
            go.transform.SetParent(car, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.LookRotation(behind ? Vector3.forward : Vector3.back);
            go.transform.localScale = new Vector3(across, across * (behind ? 0.625f : 0.25f), 1f);
            go.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var draw = go.AddComponent<MeshRenderer>();
            draw.sharedMaterial = PlateNumber(number, behind);
            draw.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        internal static Material PlateNumber(int number, bool behind) =>
            MaterialLibrary.Character(
                (behind ? "M_PlateBack_" : "M_Plate_") + number,
                MaterialLibrary.Load<Texture2D>($"Assets/_Project/Art/Vehicles/T_Plate{(behind ? "Back" : "")}_{number}.png"),
                null,
                0.3f,
                true,
                false
            );

        public static GameObject CreateJeep(string gen)
        {
            var mats = new Dictionary<string, Material>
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
                ["Amber"] = MaterialLibrary.Plain("M_Jeep_Indicator", new Color(0.95f, 0.50f, 0.05f), 0.85f),
                ["RedLight"] = MaterialLibrary.Plain("M_Jeep_TailLight", new Color(0.60f, 0.03f, 0.03f), 0.85f, 0f, Color.black),
                ["Plate"] = MaterialLibrary.Plain("M_Jeep_Plate", new Color(0.90f, 0.90f, 0.86f), 0.4f),
            };
            Material[] Resolve(GameObject model)
            {
                var src = model.GetComponentInChildren<MeshRenderer>().sharedMaterials;
                var result = new Material[src.Length];
                for (int i = 0; i < src.Length; i++)
                {
                    result[i] = mats.TryGetValue(src[i] ? src[i].name : "", out var m) ? m : mats["Dark"];
                }

                return result;
            }
            var bodyModel = MaterialLibrary.Load<GameObject>(Dir + "SM_Vehicle_Jeep_A_Body.fbx");
            var wheelModel = MaterialLibrary.Load<GameObject>(Dir + "SM_Vehicle_Jeep_A_Wheel.fbx");
            Mesh bodyMesh = bodyModel.GetComponentInChildren<MeshFilter>().sharedMesh;
            Mesh wheelMesh = wheelModel.GetComponentInChildren<MeshFilter>().sharedMesh;
            Material[] wheelMats = Resolve(wheelModel);
            Debug.Log($"IDUKKI_JEEP body bounds {bodyMesh.bounds.center} {bodyMesh.bounds.size}, wheel {wheelMesh.bounds.size}");

            var car = new GameObject("PF_Vehicle_Jeep_A");
            var t = car.transform;
            var rb = car.AddComponent<Rigidbody>();
            rb.mass = 1250f;
            rb.linearDamping = 0.03f;
            rb.angularDamping = 0.25f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var visual = new GameObject("Body");
            visual.transform.SetParent(t, false);
            visual.transform.localPosition = new Vector3(0, -RideHeight, 0);
            visual.transform.localRotation = Quaternion.Euler(0, 180, 0); // the model is exported with its bonnet towards -Z
            visual.AddComponent<MeshFilter>().sharedMesh = bodyMesh;
            visual.AddComponent<MeshRenderer>().sharedMaterials = Resolve(bodyModel);
            // The plainer body for far away; the wheels are light enough as they are.
            Mesh plain = MaterialLibrary
                .Load<GameObject>(Dir + "SM_Vehicle_Jeep_A_Body_Plain.fbx")
                .GetComponentInChildren<MeshFilter>()
                .sharedMesh;
            var far = new GameObject("BodyPlain");
            far.transform.SetParent(visual.transform, false);
            far.AddComponent<MeshFilter>().sharedMesh = plain;
            var farDraw = far.AddComponent<MeshRenderer>();
            farDraw.sharedMaterials = Resolve(MaterialLibrary.Load<GameObject>(Dir + "SM_Vehicle_Jeep_A_Body_Plain.fbx"));
            var levels = visual.AddComponent<LODGroup>();
            levels.fadeMode = LODFadeMode.None;
            levels.SetLODs(
                new[]
                {
                    new LOD(0.13f, new Renderer[] { visual.GetComponent<MeshRenderer>() }),
                    new LOD(0.004f, new Renderer[] { farDraw }),
                }
            );
            levels.RecalculateBounds();
            var spare = new GameObject("SpareWheel");
            spare.transform.SetParent(visual.transform, false);
            spare.transform.localPosition = new Vector3(-0.206f, 1.031f, 1.883f);
            spare.transform.localRotation = Quaternion.Euler(0, -90, 0);
            spare.AddComponent<MeshFilter>().sharedMesh = wheelMesh;
            spare.AddComponent<MeshRenderer>().sharedMaterials = wheelMats;

            void Collider(Vector3 centre, Vector3 size)
            {
                var c = car.AddComponent<BoxCollider>();
                c.center = centre + Vector3.down * RideHeight;
                c.size = size;
            }
            Collider(new Vector3(0, 0.86f, -0.06f), new Vector3(1.66f, 0.66f, 3.45f));
            Collider(new Vector3(0, 1.54f, -0.78f), new Vector3(1.64f, 0.76f, 2.05f));

            string[] names = { "FL", "FR", "RL", "RR" };
            var colliders = new WheelCollider[4];
            var visuals = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1) * HalfTrack;
                float z = (i < 2 ? 1 : -1) * HalfWheelbase;
                const float travel = 0.22f;
                var wgo = new GameObject("WheelCollider_" + names[i]);
                wgo.transform.SetParent(t, false);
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
                pivot.SetParent(t, false);
                pivot.localPosition = new Vector3(x, AxleHeight - RideHeight, z);
                var mesh = new GameObject("Mesh");
                mesh.transform.SetParent(pivot, false);
                mesh.transform.localRotation = Quaternion.Euler(0, x > 0 ? 0 : 180, 0); // hub faces outwards
                mesh.AddComponent<MeshFilter>().sharedMesh = wheelMesh;
                mesh.AddComponent<MeshRenderer>().sharedMaterials = wheelMats;
                colliders[i] = w;
                visuals[i] = pivot;
            }
            car.AddComponent<VehicleInput>();
            car.AddComponent<VehicleController>().Configure(colliders, visuals);
            car.GetComponent<VehicleController>().Wheels(2f * HalfWheelbase);
            // Steering wheel on the right (India drives on the left): the model's own, on its column, which belongs to the body.
            var column = new GameObject("SteeringColumn");
            column.transform.SetParent(t, false);
            column.transform.localPosition = new Vector3(0.343f, 1.154f - RideHeight, 0.040f);
            column.transform.localRotation = Quaternion.Euler(32.6f, 0f, 0f);
            if (!AssetDatabase.IsValidFolder(gen + "/Vehicles"))
            {
                AssetDatabase.CreateFolder(gen, "Vehicles");
            }

            var rim = MaterialLibrary.Load<GameObject>(Dir + "SM_Vehicle_Jeep_A_SteeringWheel.fbx");
            var steering = new GameObject("SteeringWheel");
            steering.transform.SetParent(column.transform, false);
            steering.AddComponent<MeshFilter>().sharedMesh = rim.GetComponentInChildren<MeshFilter>().sharedMesh;
            steering.AddComponent<MeshRenderer>().sharedMaterials = Resolve(rim);
            var wheelInHand = steering.AddComponent<SteeringWheel>();
            wheelInHand.Configure(car.GetComponent<VehicleController>());
            wheelInHand.ConfigureRim(0.186f);
            // The five holes of the Major's own instrument panel, in the middle of the dashboard: speed large, then temperature and charge above, oil and fuel
            // below.
            void Gauge(float across, float up, float radius, Dial.Reading reads) =>
                GaugeFactory.Add(
                    t,
                    new Vector3(across, up - RideHeight, 0.289f),
                    Vector3.back,
                    radius,
                    true,
                    car.GetComponent<VehicleController>(),
                    reads == Dial.Reading.Speed ? 120f : 1f,
                    mats["Plate"],
                    mats["Dark"],
                    mats["RedLight"],
                    reads
                );
            Gauge(0f, 1.111f, 0.042f, Dial.Reading.Speed);
            Gauge(-0.097f, 1.133f, 0.021f, Dial.Reading.Heat);
            Gauge(0.097f, 1.133f, 0.021f, Dial.Reading.Charge);
            Gauge(-0.0755f, 1.081f, 0.021f, Dial.Reading.Oil);
            Gauge(0.0755f, 1.081f, 0.021f, Dial.Reading.Fuel);
            Plate(t, "PlateFront", new Vector3(0f, 0.565f - RideHeight, 1.6695f), false, 0.56f, 1);
            Plate(t, "PlateBack", new Vector3(-0.330f, 0.8045f - RideHeight, -1.8065f), true, 0.27f, 1);
            // 4 cm ahead of where he is sat, as in the auto: set for the old body it was 10 cm behind, inside the new man's collar
            Vector3 eye = new Vector3(0.367f, 0.90f, -0.06f);
            AddMirror(t, new Vector3(0f, 1.561f - RideHeight, 0.180f), eye, 0.17f, 0.050f, mats["Dark"]);
            foreach (float side in new[] { 1f, -1f })
            {
                AddMirror(t, new Vector3(side * 0.882f, 1.337f - RideHeight, 0.236f), eye, 0.095f, 0.160f, mats["Dark"]);
            }
            // Right-hand drive: seat, eyes and door on the right.
            car.AddComponent<VehicleInWater>();
            car.AddComponent<VehicleCabin>()
                .Configure(new Vector3(0.367f, 0.22f, -0.18f), new Vector3(0.367f, -0.09f, -0.088f), eye, 1.50f, 7.5f, 1.3f, wheelInHand);
            car.GetComponent<VehicleCabin>()
                .ConfigureFeet(new Vector3(0.22f, 0.11f, 0.24f), 10f, new Vector3(0.53f, 0.12f, 0.30f), 32f, 0.583f - RideHeight);
            car.GetComponent<VehicleCabin>().ConfigurePassenger(new Vector3(-0.41f, -0.09f, -0.10f));
            // One sound source at the engine; recordings mixed by engine speed (Audio/VehicleSoundSampler).
            var voice = new GameObject("Sound");
            voice.transform.SetParent(car.transform, false);
            voice.transform.localPosition = new Vector3(0f, 0.9f, 1.1f);
            var source = voice.AddComponent<AudioSource>();
            source.outputAudioMixerGroup = Audio.AudioAssets.Group("SFX");
            source.spatialBlend = 0.85f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = 7f;
            source.maxDistance = 260f;
            voice
                .AddComponent<Idukki.Audio.VehicleAudio>()
                .Configure(car.GetComponent<VehicleController>(), car.GetComponent<VehicleInput>(), 4, Audio.AudioAssets.JeepSounds());
            VehicleEffects.AddDamage(car, visual.GetComponent<MeshFilter>(), 1f, gen);
            var prefab = PrefabUtility.SaveAsPrefabAsset(car, gen + "/Vehicles/PF_Vehicle_Jeep_A.prefab");
            Object.DestroyImmediate(car);
            return prefab;
        }

        const string AutoDir = "Assets/_Project/Art/Vehicles/Auto/";
        private static readonly int[] steered = new[] { 0 };

        /// <summary>
        /// The auto rickshaw: three wheels (one steered at the front, two driven at the back), the driver in the middle behind a
        /// handlebar, open sides. Built from the Blender model (Tools/blender/make_auto.py) and the Bajaj RE's figures (VehicleSpec.BajajRE).
        /// It stands empty, engine off and brakes on, until somebody gets in.
        /// </summary>
        public static GameObject CreateAuto(string gen)
        {
            const float radius = 0.205f;
            const float ride = 0.40f;
            const float halfTrack = 0.575f;
            const float halfBase = 1.0f;
            const float travel = 0.12f; // ride = body origin above the ground at rest
            var mats = new Dictionary<string, Material>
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
            (Mesh mesh, Material[] materials) Part(string file)
            {
                var model = MaterialLibrary.Load<GameObject>(AutoDir + file + ".fbx");
                var src = model.GetComponentInChildren<MeshRenderer>().sharedMaterials;
                var result = new Material[src.Length];
                for (int i = 0; i < src.Length; i++)
                {
                    result[i] = mats.TryGetValue(src[i] ? src[i].name : "", out var m) ? m : mats["Dark"];
                }

                return (model.GetComponentInChildren<MeshFilter>().sharedMesh, result);
            }
            var bodyPart = Part("SM_Vehicle_Auto_A_Body");
            var wheelPart = Part("SM_Vehicle_Auto_A_Wheel");
            var forkPart = Part("SM_Vehicle_Auto_A_Fork");
            var barPart = Part("SM_Vehicle_Auto_A_Handlebar");
            Debug.Log(
                $"IDUKKI_AUTO body bounds {bodyPart.mesh.bounds.center} {bodyPart.mesh.bounds.size}, wheel {wheelPart.mesh.bounds.size}"
            );
            GameObject Show(string name, Transform parent, Vector3 at, (Mesh mesh, Material[] materials) part, float turn = 180f)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = at;
                go.transform.localRotation = Quaternion.Euler(0f, turn, 0f); // the model's nose points to -Z
                go.AddComponent<MeshFilter>().sharedMesh = part.mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = part.materials;
                return go;
            }

            var car = new GameObject("PF_Vehicle_Auto_A");
            var t = car.transform;
            var rb = car.AddComponent<Rigidbody>();
            rb.mass = 437f;
            rb.linearDamping = 0.03f;
            rb.angularDamping = 0.3f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            GameObject shell = Show("Body", t, new Vector3(0f, -ride, 0f), bodyPart);
            void Collider(Vector3 centre, Vector3 size)
            {
                var c = car.AddComponent<BoxCollider>();
                c.center = centre + Vector3.down * ride;
                c.size = size;
            }
            Collider(new Vector3(0f, 0.64f, -0.10f), new Vector3(1.26f, 0.62f, 2.50f));
            Collider(new Vector3(0f, 1.38f, -0.22f), new Vector3(1.22f, 0.56f, 2.05f));

            Vector3[] at = { new Vector3(0f, 0f, halfBase), new Vector3(-halfTrack, 0f, -halfBase), new Vector3(halfTrack, 0f, -halfBase) };
            string[] names = { "F", "RL", "RR" };
            var colliders = new WheelCollider[3];
            var visuals = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                var wgo = new GameObject("WheelCollider_" + names[i]);
                wgo.transform.SetParent(t, false);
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
                pivot.SetParent(t, false);
                pivot.localPosition = at[i] + new Vector3(0f, radius - ride, 0f);
                Show("Mesh", pivot, Vector3.zero, wheelPart, at[i].x < 0f ? 180f : 0f); // hub faces outwards
                colliders[i] = w;
                visuals[i] = pivot;
            }
            car.AddComponent<VehicleInput>().enabled = false; // nobody at the controls
            var controller = car.AddComponent<VehicleController>();
            // Lock 42 degrees gives the published 2.88 m turning radius on a 2 m wheelbase. A three-wheeler tips before it slides, so the
            // driver's lock is held to what 0.42 g of sideways acceleration allows at the speed it is doing.
            controller.Configure(
                colliders,
                visuals,
                "BajajRE",
                steered,
                AutoBackWheels,
                450f,
                42f,
                new Vector3(0f, -0.08f, -0.30f),
                0.42f,
                2f * halfBase,
                16
            );
            // The fork and mudguard turn with the front wheel; the handlebar turns with them, one for one, and carries the driver's hands.
            var forkPivot = new GameObject("Fork");
            forkPivot.transform.SetParent(t, false);
            forkPivot.transform.localPosition = new Vector3(0f, radius - ride, halfBase);
            Show("Mesh", forkPivot.transform, Vector3.zero, forkPart);
            forkPivot.AddComponent<SteeringWheel>().ConfigureHandlebar(controller, Vector3.zero);
            var barPivot = new GameObject("Handlebar");
            barPivot.transform.SetParent(t, false);
            barPivot.transform.localPosition = new Vector3(0f, 1.02f - ride, 0.56f);
            Show("Mesh", barPivot.transform, Vector3.zero, barPart);
            var bar = barPivot.AddComponent<SteeringWheel>();
            bar.ConfigureHandlebar(controller, new Vector3(0.345f, 0.028f, -0.182f)); // the wrist: a palm's length behind the middle of the grip
            // The driver sits in the middle and can step out either side.
            // The speedometer's needle, on the face modelled into the handlebar's pod.
            GaugeFactory.Add(
                barPivot.transform,
                new Vector3(0f, 0.058f, -0.040f),
                new Vector3(0f, 0.45f, -0.89f),
                0.036f,
                false,
                controller,
                80f,
                mats["Dial"],
                mats["Dark"],
                mats["RedLight"]
            );
            AddMirror(t, new Vector3(0.56f, 0.74f, 0.74f), new Vector3(0f, 0.83f, 0.12f), 0.12f, 0.085f, mats["Dark"]);
            AddMirror(t, new Vector3(-0.56f, 0.74f, 0.74f), new Vector3(0f, 0.83f, 0.12f), 0.12f, 0.085f, mats["Dark"]);
            // The driver sits well forward on the bench, close to the bars, as auto drivers do: arms bent, not stretched.
            car.AddComponent<VehicleInWater>()
                .Configure(new Vector3(1.2f, 0.6f, 2.3f), new Vector3(0f, -0.1f, -0.1f), new Vector3(0f, -0.05f, -0.95f), 7f);
            car.AddComponent<VehicleCabin>()
                .Configure(
                    new Vector3(0f, 0.30f, 0.08f),
                    new Vector3(0f, -0.16f, 0.08f),
                    new Vector3(0f, 0.83f, 0.12f),
                    1.0f,
                    5.6f,
                    1.15f,
                    bar
                );
            // His ankles as he sits: 11.4 cm above the floor plate, which is his own ankle (10.1 cm) on a chappal's sole (1.3 cm). Set lower, as for
            // the first man, his toes lie in the plate.
            car.GetComponent<VehicleCabin>()
                .ConfigureFeet(new Vector3(-0.17f, 0.046f, 0.40f), 0f, new Vector3(0.17f, 0.046f, 0.40f), 8f, 0.332f - ride);
            car.GetComponent<VehicleCabin>().ConfigurePassenger(new Vector3(-0.29f, -0.18f, -0.70f));
            // One sound source at the engine, under the back seat: a single cylinder.
            var voice = new GameObject("Sound");
            voice.transform.SetParent(t, false);
            voice.transform.localPosition = new Vector3(0f, 0.2f, -1.0f);
            var source = voice.AddComponent<AudioSource>();
            source.outputAudioMixerGroup = Audio.AudioAssets.Group("SFX");
            source.spatialBlend = 0.85f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = 5f;
            source.maxDistance = 200f;
            voice
                .AddComponent<Idukki.Audio.VehicleAudio>()
                .Configure(controller, car.GetComponent<VehicleInput>(), 1, Audio.AudioAssets.AutoSounds());
            VehicleEffects.AddDamage(car, shell.GetComponent<MeshFilter>(), -1f, gen);
            var prefab = PrefabUtility.SaveAsPrefabAsset(car, gen + "/Vehicles/PF_Vehicle_Auto_A.prefab");
            Object.DestroyImmediate(car);
            return prefab;
        }
    }
}
