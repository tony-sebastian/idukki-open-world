using Idukki.Editor.Art;
using OpenWorld.Vehicles;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>Assembles the drivable jeep prefab from the Mahindra Major model (Tools/blender/convert_major.py).</summary>
    public static partial class VehicleFactory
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
                MaterialLibrary.Load<Texture2D>($"Assets/_Project/Art/Vehicles/Plates/T_Plate{(behind ? "Back" : "")}_{number}.png"),
                null,
                0.3f,
                true,
                false
            );

        public static GameObject CreateJeep(string gen) => new JeepWork(gen).Run();

        const string AutoDir = "Assets/_Project/Art/Vehicles/Auto/";
        private static readonly int[] steered = new[] { 0 };

        /// <summary>
        /// The auto rickshaw: three wheels (one steered at the front, two driven at the back), the driver in the middle behind a
        /// handlebar, open sides. Built from the Blender model (Tools/blender/make_auto.py) and the Bajaj RE's figures (VehicleSpec.BajajRE).
        /// It stands empty, engine off and brakes on, until somebody gets in.
        /// </summary>
        public static GameObject CreateAuto(string gen) => new AutoWork(gen).Run();
    }
}
