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
                ["RedLight"] = MaterialLibrary.Plain("M_Jeep_TailLight", new Color(0.60f, 0.03f, 0.03f), 0.85f),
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
            // One sound source at the engine; the sound itself is generated (Audio/VehicleSoundSynth).
            var voice = new GameObject("Sound"); voice.transform.SetParent(car.transform, false); voice.transform.localPosition = new Vector3(0f, 0.9f, 1.1f);
            var source = voice.AddComponent<AudioSource>(); source.outputAudioMixerGroup = Audio.AudioAssets.Group("SFX"); source.spatialBlend = 0.85f; source.rolloffMode = AudioRolloffMode.Logarithmic; source.minDistance = 7f; source.maxDistance = 260f;
            voice.AddComponent<Idukki.Audio.VehicleAudio>().Configure(car.GetComponent<VehicleController>(), car.GetComponent<VehicleInput>());
            if (!AssetDatabase.IsValidFolder(gen + "/Vehicles")) AssetDatabase.CreateFolder(gen, "Vehicles");
            var prefab = PrefabUtility.SaveAsPrefabAsset(car, gen + "/Vehicles/PF_Vehicle_Jeep_A.prefab"); Object.DestroyImmediate(car); return prefab;
        }
    }
}
