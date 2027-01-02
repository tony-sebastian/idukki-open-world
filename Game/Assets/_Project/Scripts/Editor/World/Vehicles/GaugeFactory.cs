using System.Collections.Generic;
using System.Globalization;
using Idukki.Editor.Art;
using OpenWorld.Vehicles;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>
    /// The round instruments of a dashboard. Everything of one that stands still and has one colour is one shape, and from further off than a few metres
    /// nothing of it is drawn: a jeep
    /// had 60 such pieces, each drawn by itself for every jeep in the picture, from across the street too.
    /// </summary>
    public static class GaugeFactory
    {
        const string Folder = "Assets/_Project/Generated/Vehicles";
        const float SeenFrom = 0.012f; // of the picture's height: about six metres for a speedometer
        const float SweepOfASpeedometer = 270f;
        const float SweepOfAGauge = 100f;
        const int Steps = 8;

        static readonly Dictionary<string, Mesh> Made = new Dictionary<string, Mesh>(); // two gauges of one size share their shape

        /// <summary>
        /// A round instrument facing the driver: a face with tick marks (left out where the model already has a face) and a red needle that reads the vehicle.
        /// <paramref name="towardsDriver"/> is the way the face looks, in the parent's space.
        /// </summary>
        internal static Dial Add(
            Transform parent,
            Vector3 at,
            Vector3 towardsDriver,
            float radius,
            bool face,
            VehicleController vehicle,
            float fullScale,
            Material faceMaterial,
            Material markMaterial,
            Material needleMaterial,
            Dial.Reading reads = Dial.Reading.Speed
        )
        {
            bool speed = reads == Dial.Reading.Speed;
            float sweep = speed ? SweepOfASpeedometer : SweepOfAGauge;
            string figures = speed ? fullScale.ToString(CultureInfo.InvariantCulture) : reads.ToString();
            var dial = new GameObject(speed ? "Speedometer" : reads + " Gauge");
            dial.transform.SetParent(parent, false);
            dial.transform.localPosition = at;
            dial.transform.localRotation = Quaternion.LookRotation(-towardsDriver.normalized, Vector3.up);

            Mesh cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            Mesh disc = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx"); // 1 across and 2 tall
            Mesh sheet = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var drawn = new List<Renderer> { Piece("Scale", Scale(speed, sweep, radius, face, cube, disc), markMaterial, dial.transform) };
            if (face)
            {
                Renderer plate = Piece("Face", disc, faceMaterial, dial.transform);
                plate.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                plate.transform.localScale = new Vector3(radius * 2f, 0.005f, radius * 2f);
                drawn.Add(plate);
            }

            // The numbers, as many as there are long marks: every quarter of the scale, drawn by Tools/assets/make_dial_numbers.py.
            var picture = MaterialLibrary.Load<Texture2D>($"Assets/_Project/Art/Vehicles/Dials/T_Dial_{figures}.png");
            Renderer numbers = Piece(
                "Numbers",
                sheet,
                MaterialLibrary.Character("M_Dial_" + figures, picture, null, 0.3f, true, false),
                dial.transform
            );
            numbers.transform.localPosition = Vector3.back * 0.0065f;
            numbers.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
            drawn.Add(numbers);
            Transform needle = AddNeedle(radius, markMaterial, needleMaterial, dial, cube, disc, drawn);

            var seen = dial.AddComponent<LODGroup>();
            seen.SetLODs(new[] { new LOD(SeenFrom, drawn.ToArray()) });
            seen.RecalculateBounds();
            var component = dial.AddComponent<Dial>();
            component.Configure(vehicle, needle, reads, fullScale, sweep);
            return component;
        }

        static Transform AddNeedle(
            float radius,
            Material markMaterial,
            Material needleMaterial,
            GameObject dial,
            Mesh cube,
            Mesh disc,
            List<Renderer> drawn
        )
        {
            Transform needle = new GameObject("Needle").transform;
            needle.SetParent(dial.transform, false);
            needle.localPosition = Vector3.back * 0.008f;
            Renderer pointer = Piece("Pointer", cube, needleMaterial, needle);
            pointer.transform.localPosition = new Vector3(0f, radius * 0.36f, 0f);
            pointer.transform.localScale = new Vector3(radius * 0.06f, radius * 0.92f, 0.0015f);
            drawn.Add(pointer);
            Renderer hub = Piece("Hub", disc, markMaterial, needle);
            hub.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            hub.transform.localScale = new Vector3(radius * 0.26f, 0.003f, radius * 0.26f);
            drawn.Add(hub);
            return needle;
        }

        static MeshRenderer Piece(string name, Mesh mesh, Material material, Transform under)
        {
            var go = new GameObject(name);
            go.transform.SetParent(under, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var drawn = go.AddComponent<MeshRenderer>();
            drawn.sharedMaterial = material;
            drawn.shadowCastingMode = ShadowCastingMode.Off;
            return drawn;
        }

        // The rim behind the face and the marks round the scale: nine on a speedometer, five on a gauge.
        static Mesh Scale(bool speed, float sweep, float radius, bool face, Mesh cube, Mesh disc)
        {
            string path = $"{Folder}/SM_Dial_{(speed ? "Speed" : "Gauge")}_{Mathf.RoundToInt(radius * 10000f)}{(face ? "_Rim" : "")}.asset";
            if (Made.TryGetValue(path, out Mesh made) && made)
            {
                return made;
            }

            var parts = new List<CombineInstance>();
            void Part(Mesh mesh, Vector3 at, Quaternion turned, Vector3 size) =>
                parts.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(at, turned, size) });
            if (face)
            {
                Part(disc, new Vector3(0f, 0f, 0.004f), Quaternion.Euler(90f, 0f, 0f), new Vector3(radius * 2.2f, 0.006f, radius * 2.2f));
            }

            for (int i = 0; i <= Steps; i += speed ? 1 : 2)
            {
                float angle = Dial.AngleFor(i, Steps, sweep) * Mathf.Deg2Rad;
                var way = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0f);
                float broad = i % 2 == 0 ? 0.07f : 0.04f;
                Part(
                    cube,
                    way * (radius * 0.84f) + Vector3.back * 0.006f,
                    Quaternion.LookRotation(Vector3.forward, way),
                    new Vector3(radius * broad, radius * 0.18f, 0.001f)
                );
            }

            var scale = new Mesh { name = System.IO.Path.GetFileNameWithoutExtension(path) };
            scale.CombineMeshes(parts.ToArray(), true, true);
            System.IO.Directory.CreateDirectory(Folder);
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(scale, path);
            Made[path] = scale;
            return scale;
        }
    }
}
