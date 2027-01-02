using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenWorld.Rules.Vehicles;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// What one feels of a vehicle: a few close shells round what is seen of it, slice after slice from tail to nose, in place of two boxes whose corners
    /// stood out into the air (the owner, 2027-01-02: he felt a blow before the motorcycle had touched the jeep). They give way like sheet metal:
    /// little grip, hardly any spring.
    /// </summary>
    static class BodyShape
    {
        const int LeastPoints = 12;
        const float Overlaps = 0.03f;

        /// <summary>How its shape is cut into shells, in metres from its origin.</summary>
        public readonly struct Cut
        {
            public readonly float Above;
            public readonly float Belt;
            public readonly int Slices;
            public readonly float HalfWidth;

            /// <param name="above">Nothing lower than this counts: sills and axles do not catch on a kerb.</param>
            /// <param name="belt">Below and above this height it has shells of its own: a bonnet is not as high as a roof.</param>
            /// <param name="slices">From tail to nose.</param>
            /// <param name="halfWidth">What stands out further to the side is a mirror, and gives way.</param>
            public Cut(float above, float belt, int slices, float halfWidth)
            {
                Above = above;
                Belt = belt;
                Slices = slices;
                HalfWidth = halfWidth;
            }
        }

        static string Folder => WorldBuild.Gen + "/Vehicles/Shells";

        public static PhysicsMaterial Metal()
        {
            string path = Folder + "/PM_Sheet_Metal.physicsMaterial";
            var metal = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (!metal)
            {
                Directory.CreateDirectory(Folder);
                metal = new PhysicsMaterial("Sheet metal");
                AssetDatabase.CreateAsset(metal, path);
            }

            metal.dynamicFriction = 0.28f;
            metal.staticFriction = 0.34f;
            metal.bounciness = 0.06f;
            metal.frictionCombine = PhysicsMaterialCombine.Average;
            metal.bounceCombine = PhysicsMaterialCombine.Minimum;
            EditorUtility.SetDirty(metal);
            return metal;
        }

        /// <summary>
        /// Puts the shells in place of its boxes. How hard it is to turn stays what the boxes made it: the vehicle handles as before.
        /// </summary>
        /// <param name="vehicle">The shells become its own; it stands at the origin, looking along z.</param>
        /// <param name="seen">What its shape is taken from.</param>
        /// <param name="model">Which <see cref="VehicleSpec"/> it is, for its weight.</param>
        /// <param name="heavy">Where its weight sits.</param>
        /// <param name="cut">Into how many.</param>
        public static void Put(GameObject vehicle, IEnumerable<MeshFilter> seen, string model, Vector3 heavy, Cut cut)
        {
            PhysicsMaterial metal = Metal();
            KeepsItsTurning(vehicle, VehicleSpec.ByModel(model).MassKg, heavy);
            Vector3[] points = seen.SelectMany(part => PointsOf(vehicle.transform, part))
                .Where(p => p.y >= cut.Above && Mathf.Abs(p.x) <= cut.HalfWidth)
                .ToArray();
            float tail = points.Min(p => p.z);
            float step = (points.Max(p => p.z) - tail) / cut.Slices;
            for (int i = 0; i < cut.Slices; i++)
            {
                float from = tail + i * step - Overlaps;
                float to = tail + (i + 1) * step + Overlaps;
                Vector3[] slice = points.Where(p => p.z >= from && p.z <= to).ToArray();
                Shell(vehicle, slice.Where(p => p.y <= cut.Belt), $"{i} low", metal);
                Shell(vehicle, slice.Where(p => p.y >= cut.Belt - Overlaps), $"{i} high", metal);
            }
        }

        /// <summary>A wheel that runs against something: a disc, without the part near the ground, which would catch on a kerb.</summary>
        public static void Disc(GameObject vehicle, Vector3 axle, float radius, float halfWidth, float above, string name)
        {
            const int round = 24;
            IEnumerable<Vector3> rim = Enumerable
                .Range(0, round)
                .Select(i => i * 2f * Mathf.PI / round)
                .Select(a => axle + new Vector3(0f, Mathf.Max(above - axle.y, Mathf.Sin(a) * radius), Mathf.Cos(a) * radius));
            Shell(vehicle, rim.SelectMany(p => new[] { p + Vector3.left * halfWidth, p + Vector3.right * halfWidth }), name, Metal());
        }

        // The engine reckons it from the shapes; here it is asked once more with the boxes, and the boxes go.
        static void KeepsItsTurning(GameObject vehicle, float mass, Vector3 heavy)
        {
            var body = vehicle.GetComponent<Rigidbody>();
            body.mass = mass;
            body.centerOfMass = heavy;
            Physics.SyncTransforms();
            Vector3 turns = body.inertiaTensor;
            Quaternion round = body.inertiaTensorRotation;
            foreach (BoxCollider box in vehicle.GetComponents<BoxCollider>())
            {
                Object.DestroyImmediate(box);
            }

            body.automaticInertiaTensor = false;
            body.inertiaTensor = turns;
            body.inertiaTensorRotation = round;
            Debug.Log($"IDUKKI_SHELL {vehicle.name} of {body.mass:0} kg turns with {turns}");
        }

        static IEnumerable<Vector3> PointsOf(Transform vehicle, MeshFilter part)
        {
            Matrix4x4 to = vehicle.worldToLocalMatrix * part.transform.localToWorldMatrix;
            return part.sharedMesh.vertices.Select(v => to.MultiplyPoint3x4(v));
        }

        // The engine makes the shell round the points itself, with at most 255 faces. Corners alone are enough for it.
        static void Shell(GameObject vehicle, IEnumerable<Vector3> of, string name, PhysicsMaterial metal)
        {
            Vector3[] points = Outermost(of.Distinct().ToArray());
            if (points.Length < LeastPoints || Flat(points))
            {
                return;
            }

            var mesh = new Mesh { name = $"{vehicle.name} shell {name}" };
            mesh.SetVertices(points);
            mesh.SetTriangles(Enumerable.Range(0, points.Length / 3 * 3).ToArray(), 0);
            mesh.RecalculateBounds();
            var shell = vehicle.AddComponent<MeshCollider>();
            shell.convex = true;
            string path = $"{Folder}/{mesh.name}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            shell.sharedMesh = mesh;
            shell.sharedMaterial = metal;
        }

        static bool Flat(Vector3[] points)
        {
            var room = new Bounds(points[0], Vector3.zero);
            foreach (Vector3 p in points)
            {
                room.Encapsulate(p);
            }

            return Mathf.Min(room.size.x, room.size.y, room.size.z) < 0.02f;
        }

        // The points furthest out in many directions: all the corners of the shell that matter.
        static Vector3[] Outermost(Vector3[] points)
        {
            const int directions = 96;
            var kept = new HashSet<Vector3>();
            for (int i = 0; i < directions && points.Length > 0; i++)
            {
                float y = 1f - (i + 0.5f) * 2f / directions;
                float round = i * 2.399963f;
                float r = Mathf.Sqrt(1f - y * y);
                var way = new Vector3(Mathf.Cos(round) * r, y, Mathf.Sin(round) * r);
                Vector3 best = points[0];
                foreach (Vector3 p in points)
                {
                    best = Vector3.Dot(p, way) > Vector3.Dot(best, way) ? p : best;
                }

                kept.Add(best);
            }

            return kept.ToArray();
        }
    }
}
