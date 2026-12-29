using System.Collections.Generic;
using Idukki.Editor.Art;
using Idukki.Vehicles;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>Assembles the drivable jeep prefab from the Blender-built body and wheel meshes (Tools/blender/make_jeep.py).</summary>
    public static class VehicleFactory
    {
        const string Dir = "Assets/_Project/Art/Vehicles/Jeep/";
        const float AxleHeight = 0.36f, HalfTrack = 0.66f, HalfWheelbase = 1.05f, RideHeight = 0.57f;   // model metres; RideHeight = body origin above ground at rest

        /// <summary>A steering wheel in the XY plane facing -Z (towards the driver): round rim, hub, three spokes (left, right, down).</summary>
        static Mesh SteeringWheelMesh(float radius, float tube)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var tri = new List<int>();
            const int around = 40, across = 10;
            for (int i = 0; i <= around; i++)
                for (int j = 0; j <= across; j++)
                {
                    float a = i * Mathf.PI * 2f / around, b = j * Mathf.PI * 2f / across; var ring = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    Vector3 normal = ring * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b); v.Add(ring * radius + normal * tube); n.Add(normal);
                }
            for (int i = 0; i < around; i++)
                for (int j = 0; j < across; j++)
                {
                    int p = i * (across + 1) + j, q = p + across + 1; tri.Add(p); tri.Add(q); tri.Add(p + 1); tri.Add(p + 1); tri.Add(q); tri.Add(q + 1);
                }
            void Slab(Vector3 centre, Vector3 size, float rollDegrees)       // a flat-shaded box, turned about Z
            {
                Quaternion r = Quaternion.Euler(0f, 0f, rollDegrees); Vector3 h = size * 0.5f;
                Vector3[] dirs = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
                foreach (Vector3 d in dirs)
                {
                    Vector3 u = Mathf.Abs(d.y) > 0.5f ? Vector3.right : Vector3.up, w = Vector3.Cross(d, u); int at = v.Count;
                    foreach ((float su, float sw) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) }) { v.Add(centre + r * Vector3.Scale(d + u * su + w * sw, h)); n.Add(r * d); }
                    tri.Add(at); tri.Add(at + 1); tri.Add(at + 2); tri.Add(at); tri.Add(at + 2); tri.Add(at + 3);
                }
            }
            float reach = radius - tube * 0.5f;
            Slab(new Vector3(-reach * 0.5f, 0f, 0.012f), new Vector3(reach, 0.030f, 0.012f), 0f); Slab(new Vector3(reach * 0.5f, 0f, 0.012f), new Vector3(reach, 0.030f, 0.012f), 0f);
            Slab(new Vector3(0f, -reach * 0.5f, 0.012f), new Vector3(0.030f, reach, 0.012f), 0f);
            for (int k = 0; k < 8; k++) Slab(new Vector3(0f, 0f, 0.008f), new Vector3(0.078f, 0.078f * 0.414f, 0.034f), k * 22.5f);        // hub: slabs turned into a 16-sided boss
            var mesh = new Mesh { name = "SM_Vehicle_Jeep_A_SteeringWheel" }; mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTriangles(tri, 0); mesh.RecalculateBounds(); return mesh;
        }

        /// <summary>The steering column: a tube from the wheel (at the origin) forward along +Z to the dashboard.</summary>
        static Mesh ColumnMesh(float radius, float length)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var tri = new List<int>(); const int sides = 14;
            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides; var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                v.Add(dir * radius + Vector3.forward * 0.02f); n.Add(dir); v.Add(dir * radius + Vector3.forward * length); n.Add(dir);
            }
            for (int i = 0; i < sides; i++) { int p = i * 2; tri.Add(p); tri.Add(p + 1); tri.Add(p + 2); tri.Add(p + 2); tri.Add(p + 1); tri.Add(p + 3); }
            var mesh = new Mesh { name = "SM_Vehicle_Jeep_A_SteeringColumn" }; mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTriangles(tri, 0); mesh.RecalculateBounds(); return mesh;
        }

        /// <summary>
        /// A round instrument facing the driver: a face with tick marks (left out where the model already has a face) and a red needle
        /// that reads the vehicle. <paramref name="towardsDriver"/> is the way the face looks, in the parent's space.
        /// </summary>
        internal static Dial AddDial(Transform parent, Vector3 at, Vector3 towardsDriver, float radius, bool face, VehicleController vehicle, float fullScale, Material faceMaterial, Material markMaterial, Material needleMaterial, Dial.Reading reads = Dial.Reading.Speed)
        {
            Mesh cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx"), disc = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
            bool speed = reads == Dial.Reading.Speed; float sweep = speed ? 270f : 100f; string figures = speed ? fullScale.ToString() : reads.ToString(); var dial = new GameObject(speed ? "Speedometer" : reads + " Gauge"); dial.transform.SetParent(parent, false); dial.transform.localPosition = at; dial.transform.localRotation = Quaternion.LookRotation(-towardsDriver.normalized, Vector3.up);
            GameObject Piece(string name, Mesh mesh, Material material, Vector3 position, Quaternion rotation, Vector3 scale, Transform under)
            {
                var go = new GameObject(name); go.transform.SetParent(under, false); go.transform.localPosition = position; go.transform.localRotation = rotation; go.transform.localScale = scale;
                go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = material; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return go;
            }
            if (face)
            {
                Piece("Bezel", disc, markMaterial, new Vector3(0f, 0f, 0.004f), Quaternion.Euler(90f, 0f, 0f), new Vector3(radius * 2.2f, 0.006f, radius * 2.2f), dial.transform);        // the built-in cylinder is 1 across and 2 tall
                Piece("Face", disc, faceMaterial, Vector3.zero, Quaternion.Euler(90f, 0f, 0f), new Vector3(radius * 2f, 0.005f, radius * 2f), dial.transform);
            }
            for (int i = 0; i <= 8; i += speed ? 1 : 2)        // nine marks round the scale of a speedometer, five on a gauge
            {
                float a = Dial.AngleFor(i, 8f, sweep) * Mathf.Deg2Rad; Vector3 dir = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f);
                Piece("Mark", cube, markMaterial, dir * radius * 0.84f + Vector3.back * 0.006f, Quaternion.LookRotation(Vector3.forward, dir), new Vector3(radius * (i % 2 == 0 ? 0.07f : 0.04f), radius * 0.18f, 0.001f), dial.transform);
            }
            // The numbers, as many as there are long marks: every quarter of the scale, drawn by Tools/assets/make_dial_numbers.py.
            Piece("Numbers", Resources.GetBuiltinResource<Mesh>("Quad.fbx"), MaterialLibrary.Character("M_Dial_" + figures, MaterialLibrary.Load<Texture2D>($"Assets/_Project/Art/Vehicles/T_Dial_{figures}.png"), null, 0.3f, true, false), Vector3.back * 0.0065f, Quaternion.identity, new Vector3(radius * 2f, radius * 2f, 1f), dial.transform);
            var needle = new GameObject("Needle").transform; needle.SetParent(dial.transform, false); needle.localPosition = Vector3.back * 0.008f;
            Piece("Pointer", cube, needleMaterial, new Vector3(0f, radius * 0.36f, 0f), Quaternion.identity, new Vector3(radius * 0.06f, radius * 0.92f, 0.0015f), needle);
            Piece("Hub", disc, markMaterial, Vector3.zero, Quaternion.Euler(90f, 0f, 0f), new Vector3(radius * 0.26f, 0.003f, radius * 0.26f), needle);
            var component = dial.AddComponent<Dial>(); component.Configure(vehicle, needle, reads, fullScale, sweep); return component;
        }

        /// <summary>A mirror in its frame, set for the driver's eye: it looks half way between him and straight back.</summary>
        internal static void AddMirror(Transform car, Vector3 at, Vector3 eye, float across, float high, Material frame)
        {
            var root = new GameObject("Mirror"); root.transform.SetParent(car, false); root.transform.localPosition = at; Vector3 back = new Vector3(0f, -0.03f, -1f).normalized, toEye = (eye - at).normalized; root.transform.localRotation = Quaternion.LookRotation(-(back + toEye).normalized, Vector3.up);          // its face looks along -Z, like every quad
            var shell = new GameObject("Frame"); shell.transform.SetParent(root.transform, false); shell.transform.localPosition = new Vector3(0f, 0f, 0.012f); shell.transform.localScale = new Vector3(across + 0.014f, high + 0.014f, 0.022f); shell.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx"); shell.AddComponent<MeshRenderer>().sharedMaterial = frame;
            var glass = new GameObject("Glass"); glass.transform.SetParent(root.transform, false); glass.transform.localScale = new Vector3(across, high, 1f); glass.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx"); var draw = glass.AddComponent<MeshRenderer>(); draw.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "M_Mirror_Glass" }; m.SetColor("_BaseColor", new Color(0.45f, 0.52f, 0.58f)); draw.sharedMaterial = MaterialLibrary.Save(m, "M_Mirror_Glass");
            root.AddComponent<Mirror>().Configure(draw, across, high);
        }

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
                ["Lights"] = MaterialLibrary.Plain("M_Jeep_Headlight", new Color(0.92f, 0.93f, 0.90f), 0.95f, 0.1f, new Color(0.25f, 0.24f, 0.20f)),
                ["Amber"] = MaterialLibrary.Plain("M_Jeep_Indicator", new Color(0.95f, 0.50f, 0.05f), 0.85f),
                ["RedLight"] = MaterialLibrary.Plain("M_Jeep_TailLight", new Color(0.60f, 0.03f, 0.03f), 0.85f, 0f, Color.black),
                ["Plate"] = MaterialLibrary.Plain("M_Jeep_Plate", new Color(0.90f, 0.90f, 0.86f), 0.4f),
            };
            Material[] Resolve(GameObject model)
            {
                var src = model.GetComponentInChildren<MeshRenderer>().sharedMaterials; var result = new Material[src.Length];
                for (int i = 0; i < src.Length; i++) result[i] = mats.TryGetValue(src[i] ? src[i].name : "", out var m) ? m : mats["Dark"];
                return result;
            }
            var bodyModel = MaterialLibrary.Load<GameObject>(Dir + "SM_Vehicle_Jeep_A_Body.fbx"); var wheelModel = MaterialLibrary.Load<GameObject>(Dir + "SM_Vehicle_Jeep_A_Wheel.fbx");
            Mesh bodyMesh = bodyModel.GetComponentInChildren<MeshFilter>().sharedMesh, wheelMesh = wheelModel.GetComponentInChildren<MeshFilter>().sharedMesh; Material[] wheelMats = Resolve(wheelModel);
            Debug.Log($"IDUKKI_JEEP body bounds {bodyMesh.bounds.center} {bodyMesh.bounds.size}, wheel {wheelMesh.bounds.size}");

            var car = new GameObject("PF_Vehicle_Jeep_A"); var t = car.transform;
            var rb = car.AddComponent<Rigidbody>(); rb.mass = 1250f; rb.linearDamping = 0.03f; rb.angularDamping = 0.25f; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var visual = new GameObject("Body"); visual.transform.SetParent(t, false); visual.transform.localPosition = new Vector3(0, -RideHeight, 0);
            visual.transform.localRotation = Quaternion.Euler(0, 180, 0);     // the model is exported with its bonnet towards -Z
            visual.AddComponent<MeshFilter>().sharedMesh = bodyMesh; visual.AddComponent<MeshRenderer>().sharedMaterials = Resolve(bodyModel);
            var spare = new GameObject("SpareWheel"); spare.transform.SetParent(visual.transform, false); spare.transform.localPosition = new Vector3(-0.18f, 1.02f, 1.95f); spare.transform.localRotation = Quaternion.Euler(0, -90, 0);
            spare.AddComponent<MeshFilter>().sharedMesh = wheelMesh; spare.AddComponent<MeshRenderer>().sharedMaterials = wheelMats;

            void Collider(Vector3 centre, Vector3 size) { var c = car.AddComponent<BoxCollider>(); c.center = centre + Vector3.down * RideHeight; c.size = size; }
            Collider(new Vector3(0, 0.80f, -0.10f), new Vector3(1.52f, 0.62f, 3.56f)); Collider(new Vector3(0, 1.45f, -0.68f), new Vector3(1.50f, 0.70f, 2.30f));

            string[] names = { "FL", "FR", "RL", "RR" }; var colliders = new WheelCollider[4]; var visuals = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1) * HalfTrack, z = (i < 2 ? 1 : -1) * HalfWheelbase; const float travel = 0.22f;
                var wgo = new GameObject("WheelCollider_" + names[i]); wgo.transform.SetParent(t, false); wgo.transform.localPosition = new Vector3(x, AxleHeight - RideHeight + travel * 0.5f, z);
                var w = wgo.AddComponent<WheelCollider>(); w.radius = AxleHeight; w.mass = 22f; w.suspensionDistance = travel; w.forceAppPointDistance = 0.12f; w.wheelDampingRate = 0.4f;
                w.suspensionSpring = new JointSpring { spring = 30000f, damper = 3200f, targetPosition = 0.5f };
                var ff = w.forwardFriction; ff.extremumSlip = 0.35f; ff.extremumValue = 1f; ff.asymptoteSlip = 0.8f; ff.asymptoteValue = 0.65f; ff.stiffness = 1.35f; w.forwardFriction = ff;
                var sf = w.sidewaysFriction; sf.extremumSlip = 0.22f; sf.extremumValue = 1f; sf.asymptoteSlip = 0.5f; sf.asymptoteValue = 0.72f; sf.stiffness = 1.45f; w.sidewaysFriction = sf;
                var pivot = new GameObject("Wheel_" + names[i]).transform; pivot.SetParent(t, false); pivot.localPosition = new Vector3(x, AxleHeight - RideHeight, z);
                var mesh = new GameObject("Mesh"); mesh.transform.SetParent(pivot, false); mesh.transform.localRotation = Quaternion.Euler(0, x > 0 ? 0 : 180, 0);   // hub faces outwards
                mesh.AddComponent<MeshFilter>().sharedMesh = wheelMesh; mesh.AddComponent<MeshRenderer>().sharedMaterials = wheelMats;
                colliders[i] = w; visuals[i] = pivot;
            }
            car.AddComponent<VehicleInput>(); car.AddComponent<VehicleController>().Configure(colliders, visuals);
            // Steering wheel on the right (India drives on the left): a thin three-spoke wheel on a raked column in front of the driver's seat.
            var column = new GameObject("SteeringColumn"); column.transform.SetParent(t, false); column.transform.localPosition = new Vector3(0.36f, 0.63f, 0.24f); column.transform.localRotation = Quaternion.Euler(32f, 0f, 0f);   // the column runs forward and down to the bulkhead; the wheel faces the driver
            if (!AssetDatabase.IsValidFolder(gen + "/Vehicles")) AssetDatabase.CreateFolder(gen, "Vehicles");
            Mesh wheelRim = SteeringWheelMesh(0.195f, 0.013f), columnMesh = ColumnMesh(0.020f, 0.30f);
            AssetDatabase.CreateAsset(wheelRim, gen + "/Vehicles/SM_Vehicle_Jeep_A_SteeringWheel.asset"); AssetDatabase.CreateAsset(columnMesh, gen + "/Vehicles/SM_Vehicle_Jeep_A_SteeringColumn.asset");
            column.AddComponent<MeshFilter>().sharedMesh = columnMesh; column.AddComponent<MeshRenderer>().sharedMaterial = mats["Dark"];
            var steering = new GameObject("SteeringWheel"); steering.transform.SetParent(column.transform, false);
            steering.AddComponent<MeshFilter>().sharedMesh = wheelRim; steering.AddComponent<MeshRenderer>().sharedMaterial = mats["Dark"];
            var wheelInHand = steering.AddComponent<SteeringWheel>(); wheelInHand.Configure(car.GetComponent<VehicleController>());
            // A speedometer on the face of the dashboard above the column, seen through the top half of the steering wheel.
            AddDial(t, new Vector3(0.36f, 0.615f, 0.455f), new Vector3(0f, 0.28f, -1f), 0.044f, true, car.GetComponent<VehicleController>(), 120f, mats["Plate"], mats["Dark"], mats["RedLight"]);
            foreach ((float side, Dial.Reading reads) in new[] { (-1f, Dial.Reading.Fuel), (1f, Dial.Reading.Heat) }) AddDial(t, new Vector3(0.36f + side * 0.080f, 0.600f, 0.455f), new Vector3(0f, 0.28f, -1f), 0.026f, true, car.GetComponent<VehicleController>(), 1f, mats["Plate"], mats["Dark"], mats["RedLight"], reads);
            AddMirror(t, new Vector3(0.02f, 1.03f, 0.34f), new Vector3(0.36f, 0.88f, -0.22f), 0.20f, 0.060f, mats["Dark"]);
            AddMirror(t, new Vector3(0.93f, 0.80f, 0.42f), new Vector3(0.36f, 0.88f, -0.22f), 0.13f, 0.085f, mats["Dark"]); AddMirror(t, new Vector3(-0.93f, 0.80f, 0.42f), new Vector3(0.36f, 0.88f, -0.22f), 0.13f, 0.085f, mats["Dark"]);
            // Right-hand drive: seat, eyes and door on the right.
            car.AddComponent<VehicleInWater>();
            car.AddComponent<VehicleCabin>().Configure(new Vector3(0.36f, 0.2f, -0.2f), new Vector3(0.36f, -0.11f, -0.22f), new Vector3(0.36f, 0.88f, -0.22f), 1.45f, 7.5f, 1.3f, wheelInHand);
            car.GetComponent<VehicleCabin>().ConfigureFeet(new Vector3(0.21f, 0.15f, 0.20f), 10f, new Vector3(0.49f, 0.16f, 0.26f), 32f, 0.625f - RideHeight);
            // One sound source at the engine; recordings mixed by engine speed (Audio/VehicleSoundSampler).
            var voice = new GameObject("Sound"); voice.transform.SetParent(car.transform, false); voice.transform.localPosition = new Vector3(0f, 0.9f, 1.1f);
            var source = voice.AddComponent<AudioSource>(); source.outputAudioMixerGroup = Audio.AudioAssets.Group("SFX"); source.spatialBlend = 0.85f; source.rolloffMode = AudioRolloffMode.Logarithmic; source.minDistance = 7f; source.maxDistance = 260f;
            voice.AddComponent<Idukki.Audio.VehicleAudio>().Configure(car.GetComponent<VehicleController>(), car.GetComponent<VehicleInput>(), 4, Audio.AudioAssets.JeepSounds());
            VehicleEffects.AddDamage(car, visual.GetComponent<MeshFilter>(), 1f, gen);
            var prefab = PrefabUtility.SaveAsPrefabAsset(car, gen + "/Vehicles/PF_Vehicle_Jeep_A.prefab"); Object.DestroyImmediate(car); return prefab;
        }

        const string AutoDir = "Assets/_Project/Art/Vehicles/Auto/";

        /// <summary>
        /// The auto rickshaw: three wheels (one steered at the front, two driven at the back), the driver in the middle behind a
        /// handlebar, open sides. Built from the Blender model (Tools/blender/make_auto.py) and the Bajaj RE's figures (VehicleSpec.BajajRE).
        /// It stands empty, engine off and brakes on, until somebody gets in.
        /// </summary>
        public static GameObject CreateAuto(string gen)
        {
            const float radius = 0.205f, ride = 0.40f, halfTrack = 0.575f, halfBase = 1.0f, travel = 0.12f;      // ride = body origin above the ground at rest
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
                ["Lights"] = MaterialLibrary.Plain("M_Auto_Headlight", new Color(0.92f, 0.93f, 0.90f), 0.95f, 0.1f, new Color(0.25f, 0.24f, 0.20f)),
                ["Amber"] = MaterialLibrary.Plain("M_Auto_Indicator", new Color(0.95f, 0.50f, 0.05f), 0.85f),
                ["RedLight"] = MaterialLibrary.Plain("M_Auto_TailLight", new Color(0.60f, 0.03f, 0.03f), 0.85f, 0f, Color.black),
                ["Plate"] = MaterialLibrary.Plain("M_Auto_Plate", new Color(0.92f, 0.80f, 0.20f), 0.4f),       // yellow plate: a hired vehicle
                ["Dial"] = MaterialLibrary.Plain("M_Auto_Dial", new Color(0.86f, 0.86f, 0.82f), 0.45f),
            };
            (Mesh mesh, Material[] materials) Part(string file)
            {
                var model = MaterialLibrary.Load<GameObject>(AutoDir + file + ".fbx"); var src = model.GetComponentInChildren<MeshRenderer>().sharedMaterials; var result = new Material[src.Length];
                for (int i = 0; i < src.Length; i++) result[i] = mats.TryGetValue(src[i] ? src[i].name : "", out var m) ? m : mats["Dark"];
                return (model.GetComponentInChildren<MeshFilter>().sharedMesh, result);
            }
            var bodyPart = Part("SM_Vehicle_Auto_A_Body"); var wheelPart = Part("SM_Vehicle_Auto_A_Wheel"); var forkPart = Part("SM_Vehicle_Auto_A_Fork"); var barPart = Part("SM_Vehicle_Auto_A_Handlebar");
            Debug.Log($"IDUKKI_AUTO body bounds {bodyPart.mesh.bounds.center} {bodyPart.mesh.bounds.size}, wheel {wheelPart.mesh.bounds.size}");
            GameObject Show(string name, Transform parent, Vector3 at, (Mesh mesh, Material[] materials) part, float turn = 180f)
            {
                var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = at; go.transform.localRotation = Quaternion.Euler(0f, turn, 0f);     // the model's nose points to -Z
                go.AddComponent<MeshFilter>().sharedMesh = part.mesh; go.AddComponent<MeshRenderer>().sharedMaterials = part.materials; return go;
            }

            var car = new GameObject("PF_Vehicle_Auto_A"); var t = car.transform;
            var rb = car.AddComponent<Rigidbody>(); rb.mass = 437f; rb.linearDamping = 0.03f; rb.angularDamping = 0.3f; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            GameObject shell = Show("Body", t, new Vector3(0f, -ride, 0f), bodyPart);
            void Collider(Vector3 centre, Vector3 size) { var c = car.AddComponent<BoxCollider>(); c.center = centre + Vector3.down * ride; c.size = size; }
            Collider(new Vector3(0f, 0.64f, -0.10f), new Vector3(1.26f, 0.62f, 2.50f)); Collider(new Vector3(0f, 1.38f, -0.22f), new Vector3(1.22f, 0.56f, 2.05f));

            Vector3[] at = { new Vector3(0f, 0f, halfBase), new Vector3(-halfTrack, 0f, -halfBase), new Vector3(halfTrack, 0f, -halfBase) }; string[] names = { "F", "RL", "RR" };
            var colliders = new WheelCollider[3]; var visuals = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                var wgo = new GameObject("WheelCollider_" + names[i]); wgo.transform.SetParent(t, false); wgo.transform.localPosition = at[i] + new Vector3(0f, radius - ride + travel * 0.5f, 0f);
                var w = wgo.AddComponent<WheelCollider>(); w.radius = radius; w.mass = 10f; w.suspensionDistance = travel; w.forceAppPointDistance = 0.06f; w.wheelDampingRate = 0.3f;
                w.suspensionSpring = new JointSpring { spring = 24000f, damper = 2100f, targetPosition = 0.5f };
                var ff = w.forwardFriction; ff.extremumSlip = 0.35f; ff.extremumValue = 1f; ff.asymptoteSlip = 0.8f; ff.asymptoteValue = 0.65f; ff.stiffness = 1.25f; w.forwardFriction = ff;
                var sf = w.sidewaysFriction; sf.extremumSlip = 0.22f; sf.extremumValue = 1f; sf.asymptoteSlip = 0.5f; sf.asymptoteValue = 0.72f; sf.stiffness = 1.3f; w.sidewaysFriction = sf;
                var pivot = new GameObject("Wheel_" + names[i]).transform; pivot.SetParent(t, false); pivot.localPosition = at[i] + new Vector3(0f, radius - ride, 0f);
                Show("Mesh", pivot, Vector3.zero, wheelPart, at[i].x < 0f ? 180f : 0f);       // hub faces outwards
                colliders[i] = w; visuals[i] = pivot;
            }
            car.AddComponent<VehicleInput>().enabled = false;          // nobody at the controls
            var controller = car.AddComponent<VehicleController>();
            // Lock 42 degrees gives the published 2.88 m turning radius on a 2 m wheelbase. A three-wheeler tips before it slides, so the
            // driver's lock is held to what 0.42 g of sideways acceleration allows at the speed it is doing.
            controller.Configure(colliders, visuals, "BajajRE", new[] { 0 }, new[] { 1, 2 }, 450f, 42f, new Vector3(0f, -0.08f, -0.30f), 0.42f, 2f * halfBase, 16);
            // The fork and mudguard turn with the front wheel; the handlebar turns with them, one for one, and carries the driver's hands.
            var forkPivot = new GameObject("Fork"); forkPivot.transform.SetParent(t, false); forkPivot.transform.localPosition = new Vector3(0f, radius - ride, halfBase);
            Show("Mesh", forkPivot.transform, Vector3.zero, forkPart); forkPivot.AddComponent<SteeringWheel>().ConfigureHandlebar(controller, Vector3.zero);
            var barPivot = new GameObject("Handlebar"); barPivot.transform.SetParent(t, false); barPivot.transform.localPosition = new Vector3(0f, 1.02f - ride, 0.56f);
            Show("Mesh", barPivot.transform, Vector3.zero, barPart); var bar = barPivot.AddComponent<SteeringWheel>(); bar.ConfigureHandlebar(controller, new Vector3(0.345f, 0.028f, -0.182f));       // the wrist: a palm's length behind the middle of the grip
            // The driver sits in the middle and can step out either side.
            // The speedometer's needle, on the face modelled into the handlebar's pod.
            AddDial(barPivot.transform, new Vector3(0f, 0.058f, -0.040f), new Vector3(0f, 0.45f, -0.89f), 0.036f, false, controller, 80f, mats["Dial"], mats["Dark"], mats["RedLight"]);
            AddMirror(t, new Vector3(0.56f, 0.74f, 0.74f), new Vector3(0f, 0.83f, 0.12f), 0.12f, 0.085f, mats["Dark"]); AddMirror(t, new Vector3(-0.56f, 0.74f, 0.74f), new Vector3(0f, 0.83f, 0.12f), 0.12f, 0.085f, mats["Dark"]);
            // The driver sits well forward on the bench, close to the bars, as auto drivers do: arms bent, not stretched.
            car.AddComponent<VehicleInWater>().Configure(new Vector3(1.2f, 0.6f, 2.3f), new Vector3(0f, -0.1f, -0.1f), new Vector3(0f, -0.05f, -0.95f), 7f);
            car.AddComponent<VehicleCabin>().Configure(new Vector3(0f, 0.30f, 0.08f), new Vector3(0f, -0.16f, 0.08f), new Vector3(0f, 0.83f, 0.12f), 1.0f, 5.6f, 1.15f, bar);
            car.GetComponent<VehicleCabin>().ConfigureFeet(new Vector3(-0.17f, 0.022f, 0.40f), 0f, new Vector3(0.17f, 0.022f, 0.40f), 8f, 0.332f - ride); car.GetComponent<VehicleCabin>().ConfigurePassenger(new Vector3(-0.29f, -0.18f, -0.70f));
            // One sound source at the engine, under the back seat: a single cylinder.
            var voice = new GameObject("Sound"); voice.transform.SetParent(t, false); voice.transform.localPosition = new Vector3(0f, 0.2f, -1.0f);
            var source = voice.AddComponent<AudioSource>(); source.outputAudioMixerGroup = Audio.AudioAssets.Group("SFX"); source.spatialBlend = 0.85f; source.rolloffMode = AudioRolloffMode.Logarithmic; source.minDistance = 5f; source.maxDistance = 200f;
            voice.AddComponent<Idukki.Audio.VehicleAudio>().Configure(controller, car.GetComponent<VehicleInput>(), 1, Audio.AudioAssets.AutoSounds());
            VehicleEffects.AddDamage(car, shell.GetComponent<MeshFilter>(), -1f, gen);
            var prefab = PrefabUtility.SaveAsPrefabAsset(car, gen + "/Vehicles/PF_Vehicle_Auto_A.prefab"); Object.DestroyImmediate(car); return prefab;
        }
    }
}
