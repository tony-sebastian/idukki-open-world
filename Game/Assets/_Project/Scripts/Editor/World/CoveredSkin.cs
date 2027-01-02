using System;
using System.Collections.Generic;
using System.Linq;
using Idukki.Rules.Dress;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Skin that clothes cover is not drawn (P-0070): what is not there cannot come through, whatever he does. It is what games do, and what was done here for
    /// everybody but the player,
    /// because he changes his clothes. So he gets one body for each way he can be dressed (<see cref="UnderCloth"/>), the same points with fewer faces, and the
    /// mundu one for under the
    /// shirt. Near every edge of a garment the skin stays, or one could look into him there.
    /// </summary>
    public static class CoveredSkin
    {
        const float OverTheAnkle = 0.17f; // his heel comes out behind when he walks, and his foot must have a leg
        const float OverTheKnee = 0.05f;
        const float FromAnEdge = 0.045f;
        const float HipsOverTheHem = 0.28f; // on a seat: pushed up over his thighs as by a motorcycle, a folded mundu still covers this
        const float FromTheTailBehind = 0.038f; // he leans forward when he goes, and the shirt's tail goes up behind
        const float FromTheTailInFront = 0.012f; // and in front his thigh lifts the mundu against it
        const float FromTheHemOfTheMundu = 0.008f;
        const float SlimmerAtTheHem = 0.014f;
        const float ClothWithin = 0.09f;
        const float DoubleWithin = 0.012f;
        const int Shapes = 3; // simpler shapes for further off

        /// <returns>His body for each way of being dressed, in the order of <see cref="UnderCloth"/>.</returns>
        public static Mesh[] Bodies(
            GameObject person,
            SkinnedMeshRenderer body,
            SkinnedMeshRenderer shirt,
            SkinnedMeshRenderer down,
            SkinnedMeshRenderer up,
            string folder
        )
        {
            Vector3[] at = Places(person, body);
            bool[] legs = Legs(body);
            bool[] shirtOver = Under(body, shirt, FromAnEdge);
            Bounds hangs = Box(Places(person, down));
            Bounds folded = Box(Places(person, up));
            bool[] downOver = Between(at, legs, hangs.min.y + OverTheAnkle, hangs.max.y - FromAnEdge);
            bool[] upOver = Between(at, legs, folded.min.y + OverTheKnee, folded.max.y - FromAnEdge);
            // The hem is not level all round: over that, what lies right under the cloth goes as well.
            downOver = Either(downOver, Under(body, down, FromTheHemOfTheMundu));
            upOver = Either(upOver, Under(body, up, FromTheHemOfTheMundu));
            bool[] nothing = new bool[at.Length];
            bool[] seated = Between(at, legs, folded.min.y + HipsOverTheHem, folded.max.y - FromAnEdge); // his lap is covered, and nobody looks in there
            Vector3[] drawnIn = DrawnIn(body, at, legs, folded.min.y);
            Mesh Made(UnderCloth way, bool[] a, bool[] b)
            {
                bool up = way is UnderCloth.ShirtAndMunduUp or UnderCloth.MunduUp;
                return Without(body.sharedMesh, i => a[i] || b[i], $"{folder}/Body_{way}.asset", up ? drawnIn : null);
            }

            return new[]
            {
                body.sharedMesh,
                Made(UnderCloth.MunduAndShirt, shirtOver, downOver),
                Made(UnderCloth.ShirtAndMunduUp, shirtOver, upOver),
                Made(UnderCloth.Mundu, nothing, downOver),
                Made(UnderCloth.MunduUp, nothing, upOver),
                Made(UnderCloth.Shirt, shirtOver, nothing),
                Made(UnderCloth.SeatedInShirtAndMundu, shirtOver, seated),
                Made(UnderCloth.SeatedInMundu, nothing, seated),
            };
        }

        /// <summary>The mundu as it lies under a shirt: what the shirt covers is not there.</summary>
        public static Mesh UnderTheShirt(GameObject person, SkinnedMeshRenderer mundu, SkinnedMeshRenderer shirt, string folder)
        {
            Vector3[] at = Places(person, mundu);
            float middle = Box(at).center.z;
            bool[] behind = Under(mundu, shirt, FromTheTailBehind, true);
            bool[] inFront = Under(mundu, shirt, FromTheTailInFront, true);
            return Without(mundu.sharedMesh, i => at[i].z > middle ? inFront[i] : behind[i], $"{folder}/{mundu.name}_UnderShirt.asset");
        }

        /// <summary>
        /// The shirt with one layer below his waist. Its hem is turned in and its front lies double: moved as cloth, each layer goes its own way and the inner
        /// one, unlit, comes out as
        /// dark patches that jump about (P-0071).
        /// </summary>
        public static Mesh OneLayer(GameObject person, SkinnedMeshRenderer shirt, float below, string folder)
        {
            Vector3[] at = Places(person, shirt);
            Vector3 middle = Box(at).center;
            var outer = new GameObject("Shirt to feel for");
            var shape = new Mesh
            {
                indexFormat = UnityEngine.Rendering.IndexFormat.UInt32,
                vertices = at,
                triangles = shirt.sharedMesh.triangles,
            };
            var collider = outer.AddComponent<MeshCollider>();
            collider.sharedMesh = shape;
            bool before = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            Physics.SyncTransforms();
            bool Behind(Vector3 p)
            {
                Vector3 way = new Vector3(p.x - middle.x, 0f, p.z - middle.z).normalized;
                return p.y < below && collider.Raycast(new Ray(p + way * 0.0006f, way), out _, DoubleWithin);
            }

            bool Inner(int a, int b, int c) => Behind((at[a] + at[b] + at[c]) / 3f);
            Mesh one = Without(shirt.sharedMesh, Inner, $"{folder}/{shirt.name}_OneLayer.asset");
            Physics.queriesHitBackfaces = before;
            Object.DestroyImmediate(outer);
            Object.DestroyImmediate(shape);
            return one;
        }

        static Vector3[] Places(GameObject person, SkinnedMeshRenderer part)
        {
            var now = new Mesh();
            part.BakeMesh(now, true);
            Matrix4x4 to = person.transform.worldToLocalMatrix * part.transform.localToWorldMatrix;
            Vector3[] at = Array.ConvertAll(now.vertices, v => to.MultiplyPoint3x4(v));
            Object.DestroyImmediate(now);
            return at;
        }

        static Bounds Box(Vector3[] at)
        {
            var box = new Bounds(at[0], Vector3.zero);
            foreach (Vector3 p in at)
            {
                box.Encapsulate(p);
            }

            return box;
        }

        // Points that hang on a leg or the hips, by the bone that holds them most.
        static bool[] Legs(SkinnedMeshRenderer body)
        {
            bool[] leg = Array.ConvertAll(body.bones, b => b.name.EndsWith("Hips", StringComparison.Ordinal) || b.name.Contains("Leg"));
            return Array.ConvertAll(body.sharedMesh.boneWeights, w => leg[w.boneIndex0]);
        }

        static bool[] Between(Vector3[] at, bool[] which, float low, float high)
        {
            return at.Select((p, i) => which[i] && p.y > low && p.y < high).ToArray();
        }

        // At the hem of the folded mundu his thigh swells through the cloth as he runs. There it is a little slimmer, by less than anybody sees.
        static Vector3[] DrawnIn(SkinnedMeshRenderer body, Vector3[] at, bool[] legs, float hem)
        {
            Vector3[] places = body.sharedMesh.vertices;
            Vector3[] outwards = body.sharedMesh.normals;
            for (int i = 0; i < places.Length; i++)
            {
                if (!legs[i])
                {
                    continue;
                }

                float much = Mathf.SmoothStep(0f, SlimmerAtTheHem, Mathf.InverseLerp(hem - 0.05f, hem + 0.03f, at[i].y));
                places[i] -= body.transform.InverseTransformVector(body.transform.TransformDirection(outwards[i]) * much);
            }

            return places;
        }

        static bool[] Either(bool[] a, bool[] b) => a.Select((it, i) => it || b[i]).ToArray();

        // Straight out of the skin there is cloth, and there is cloth out of all the skin round it. A cloth has folds that face every way: with them
        // it is enough that there is cloth between them and somebody who looks at him from outside.
        static bool[] Under(SkinnedMeshRenderer inner, SkinnedMeshRenderer cloth, float margin, bool folds = false)
        {
            var over = new GameObject("Cloth to feel for");
            var shape = new Mesh();
            cloth.BakeMesh(shape, true);
            over.transform.SetPositionAndRotation(cloth.transform.position, cloth.transform.rotation);
            over.transform.localScale = cloth.transform.lossyScale;
            var collider = over.AddComponent<MeshCollider>();
            collider.sharedMesh = shape;
            bool before = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            Physics.SyncTransforms();
            var now = new Mesh();
            inner.BakeMesh(now, true);
            Matrix4x4 to = inner.transform.localToWorldMatrix;
            Vector3[] at = Array.ConvertAll(now.vertices, v => to.MultiplyPoint3x4(v));
            Vector3[] outwards = Array.ConvertAll(now.normals, n => to.MultiplyVector(n).normalized);
            Vector3 middle = cloth.bounds.center;
            Vector3 FromTheMiddle(Vector3 p) => new Vector3(p.x - middle.x, 0f, p.z - middle.z).normalized;
            bool Over(Vector3 p, Vector3 way) => collider.Raycast(new Ray(p - way * 0.004f, way), out _, ClothWithin);
            bool[] covered = at.Select((p, i) => Over(p, outwards[i]) || (folds && Over(p, FromTheMiddle(p)))).ToArray();
            Physics.queriesHitBackfaces = before;
            Object.DestroyImmediate(over);
            Object.DestroyImmediate(shape);
            Object.DestroyImmediate(now);
            return AwayFromTheOpen(at, covered, margin);
        }

        static bool[] AwayFromTheOpen(Vector3[] at, bool[] covered, float margin)
        {
            (int, int, int) Key(Vector3 p) =>
                (Mathf.FloorToInt(p.x / margin), Mathf.FloorToInt(p.y / margin), Mathf.FloorToInt(p.z / margin));
            var open = new Dictionary<(int, int, int), List<Vector3>>();
            for (int i = 0; i < at.Length; i++)
            {
                if (covered[i])
                {
                    continue;
                }

                if (!open.TryGetValue(Key(at[i]), out List<Vector3> here))
                {
                    open[Key(at[i])] = here = new List<Vector3>();
                }

                here.Add(at[i]);
            }

            bool NearTheOpen(Vector3 p)
            {
                (int x, int y, int z) = Key(p);
                for (int k = 0; k < 27; k++)
                {
                    if (!open.TryGetValue((x + k % 3 - 1, y + k / 3 % 3 - 1, z + k / 9 - 1), out List<Vector3> near))
                    {
                        continue;
                    }

                    if (near.Any(o => (o - p).sqrMagnitude < margin * margin))
                    {
                        return true;
                    }
                }

                return false;
            }

            return at.Select((p, i) => covered[i] && !NearTheOpen(p)).ToArray();
        }

        static Mesh Without(Mesh whole, Func<int, bool> hidden, string path, Vector3[] places = null) =>
            Without(whole, (a, b, c) => hidden(a) && hidden(b) && hidden(c), path, places);

        static Mesh Without(Mesh whole, Func<int, int, int, bool> hidden, string path, Vector3[] places = null)
        {
            Mesh mesh = Object.Instantiate(whole);
            if (places != null)
            {
                mesh.vertices = places;
            }

            mesh.name = System.IO.Path.GetFileNameWithoutExtension(path);
            int faces = 0;
            int kept = 0;
            var parts = new List<int[]>();
            for (int part = 0; part < whole.subMeshCount; part++)
            {
                int[] corners = whole.GetTriangles(part);
                var left = new List<int>(corners.Length);
                for (int i = 0; i < corners.Length; i += 3)
                {
                    if (hidden(corners[i], corners[i + 1], corners[i + 2]))
                    {
                        continue;
                    }

                    left.Add(corners[i]);
                    left.Add(corners[i + 1]);
                    left.Add(corners[i + 2]);
                }

                faces += corners.Length / 3;
                kept += left.Count / 3;
                parts.Add(left.ToArray());
            }

            mesh.lodCount = 1;
            for (int part = 0; part < parts.Count; part++)
            {
                mesh.SetTriangles(parts[part], part, false);
            }

            mesh.bounds = whole.bounds;
            if (whole.lodCount > 1)
            {
                MeshLodUtility.GenerateMeshLods(mesh, Shapes);
            }

            Debug.Log($"IDUKKI_COVERED {mesh.name}: {kept} of {faces} faces are drawn, {mesh.lodCount} shapes");
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
    }
}
