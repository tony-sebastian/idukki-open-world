using Idukki.Vehicles;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>Builds the grey-box jeep prefab used until a real vehicle model is imported. Physics setup is final-quality; the look is not.</summary>
    public static class VehiclePlaceholderFactory
    {
        public static GameObject CreateJeepPrefab(string gen)
        {
            Material body = WorldImporter.Lit(gen, "M_Jeep_Body_Placeholder", new Color(0.13f, 0.30f, 0.17f), 0.6f);
            Material dark = WorldImporter.Lit(gen, "M_Jeep_Rubber_Placeholder", new Color(0.04f, 0.04f, 0.04f), 0.1f);
            Material glass = WorldImporter.Lit(gen, "M_Jeep_Glass_Placeholder", new Color(0.50f, 0.66f, 0.76f), 0.95f);
            Material metal = WorldImporter.Lit(gen, "M_Jeep_Metal_Placeholder", new Color(0.80f, 0.80f, 0.78f), 0.7f);

            var car = new GameObject("PF_Jeep_Placeholder"); var t = car.transform;
            var rb = car.AddComponent<Rigidbody>(); rb.mass = 1300f; rb.linearDamping = 0.05f; rb.angularDamping = 0.6f; rb.interpolation = RigidbodyInterpolation.Interpolate;
            WorldImporter.Box(t, "Chassis", new Vector3(0, 0.15f, 0), new Vector3(1.75f, 0.55f, 3.7f), body, true);
            WorldImporter.Box(t, "Bonnet", new Vector3(0, 0.55f, 1.2f), new Vector3(1.6f, 0.3f, 1.25f), body, true);
            WorldImporter.Box(t, "Cabin", new Vector3(0, 0.95f, -0.45f), new Vector3(1.65f, 1.0f, 2.1f), body, true);
            WorldImporter.Box(t, "Windscreen", new Vector3(0, 1.0f, 0.62f), new Vector3(1.5f, 0.6f, 0.06f), glass, false);
            WorldImporter.Box(t, "WindowL", new Vector3(-0.835f, 1.05f, -0.4f), new Vector3(0.04f, 0.5f, 1.5f), glass, false);
            WorldImporter.Box(t, "WindowR", new Vector3(0.835f, 1.05f, -0.4f), new Vector3(0.04f, 0.5f, 1.5f), glass, false);
            WorldImporter.Box(t, "BumperF", new Vector3(0, -0.05f, 1.92f), new Vector3(1.85f, 0.2f, 0.16f), dark, false);
            WorldImporter.Box(t, "BumperR", new Vector3(0, -0.05f, -1.92f), new Vector3(1.85f, 0.2f, 0.16f), dark, false);
            WorldImporter.Box(t, "Spare", new Vector3(0, 0.75f, -1.6f), new Vector3(0.78f, 0.12f, 0.78f), dark, false, PrimitiveType.Cylinder).localRotation = Quaternion.Euler(90, 0, 0);

            Vector3[] wp = { new(-0.88f, -0.25f, 1.25f), new(0.88f, -0.25f, 1.25f), new(-0.88f, -0.25f, -1.25f), new(0.88f, -0.25f, -1.25f) };
            string[] names = { "FL", "FR", "RL", "RR" }; var colliders = new WheelCollider[4]; var visuals = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                var wgo = new GameObject("WheelCollider_" + names[i]); wgo.transform.SetParent(t, false); wgo.transform.localPosition = wp[i];
                var w = wgo.AddComponent<WheelCollider>(); w.radius = 0.4f; w.mass = 25f; w.suspensionDistance = 0.3f; w.forceAppPointDistance = 0.1f;
                w.suspensionSpring = new JointSpring { spring = 38000f, damper = 4200f, targetPosition = 0.5f };
                var ff = w.forwardFriction; ff.stiffness = 1.6f; w.forwardFriction = ff; var sf = w.sidewaysFriction; sf.stiffness = 1.7f; w.sidewaysFriction = sf;
                var pivot = new GameObject("Wheel_" + names[i]).transform; pivot.SetParent(t, false); pivot.localPosition = wp[i];
                WorldImporter.Box(pivot, "Tyre", Vector3.zero, new Vector3(0.8f, 0.14f, 0.8f), dark, false, PrimitiveType.Cylinder).localRotation = Quaternion.Euler(0, 0, 90);
                WorldImporter.Box(pivot, "Hub", Vector3.zero, new Vector3(0.42f, 0.15f, 0.42f), metal, false, PrimitiveType.Cylinder).localRotation = Quaternion.Euler(0, 0, 90);
                colliders[i] = w; visuals[i] = pivot;
            }
            car.AddComponent<VehicleInput>(); car.AddComponent<VehicleController>().Configure(colliders, visuals);
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Prefabs/Vehicles")) AssetDatabase.CreateFolder("Assets/_Project/Prefabs", "Vehicles");
            var prefab = PrefabUtility.SaveAsPrefabAsset(car, "Assets/_Project/Prefabs/Vehicles/PF_Jeep_Placeholder.prefab"); Object.DestroyImmediate(car); return prefab;
        }
    }
}
