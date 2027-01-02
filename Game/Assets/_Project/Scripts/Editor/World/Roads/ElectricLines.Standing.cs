using System.Collections.Generic;
using System.Linq;
using Idukki.Editor.Art;
using OpenWorld.Rules.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    public static partial class ElectricLines
    {
        const string Models = "Assets/_Project/Art/Props/ElectricPost/SM_Prop_ElectricPost_";
        const float DetailTo = 45f;
        const float FarTo = 420f;

        static void Stand(WorldBuild build, List<Post> posts, Transform root)
        {
            Mesh arm = StreetLamps.ArmShape();
            build.Meshes.Add(arm, "Street Lamp");
            foreach (Post post in posts)
            {
                float high = post.High ? 7.5f : 6.5f;
                GameObject go = Model(post.High ? "High" : "Low", post.Foot, post.Turn, root);
                var body = go.AddComponent<BoxCollider>();
                body.center = Vector3.up * high * 0.5f;
                body.size = new Vector3(0.11f, high, 0.28f);
                if (post.Lamp)
                {
                    StreetLamps.Hang(arm, post.Foot, post.Road, root);
                }
            }

            foreach (IGrouping<(int, int), Post> cell in posts.GroupBy(p => (TreeCells.At(p.Foot.x), TreeCells.At(p.Foot.z))))
            {
                FarPosts(build, cell, root);
            }
        }

        /// <summary>One of the models, seen from near by.</summary>
        static GameObject Model(string kind, Vector3 foot, Quaternion turn, Transform root)
        {
            var go = new GameObject("Electric Post");
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(foot, turn);
            var model = MaterialLibrary.Load<GameObject>($"{Models}{kind}_Body.fbx");
            var look = new GameObject("Look");
            look.transform.SetParent(go.transform, false);
            look.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // exported with its front towards -Z, like the vehicles
            look.AddComponent<MeshFilter>().sharedMesh = model.GetComponentInChildren<MeshFilter>().sharedMesh;
            var draw = look.AddComponent<MeshRenderer>();
            draw.sharedMaterials = model.GetComponentInChildren<MeshRenderer>().sharedMaterials.Select(m => Look(m.name)).ToArray();
            draw.shadowCastingMode = ShadowCastingMode.On;
            SeenUpTo(go, draw, kind == "Transformer" ? DetailTo * 4f : DetailTo);
            return go;
        }

        static Material Look(string slot) =>
            slot.Split(' ')[0] switch
            {
                "Concrete" => MaterialLibrary.Pbr("M_Concrete_Worn", "WornConcrete", 2.5f, Surfaces.Concrete),
                "Metal" => MaterialLibrary.Plain("M_Post_Iron", new Color(0.42f, 0.43f, 0.44f), 0.42f, 0.7f),
                "Porcelain" => MaterialLibrary.Plain("M_Post_Porcelain", new Color(0.13f, 0.035f, 0.02f), 0.80f),
                "Paint" => MaterialLibrary.Plain("M_Post_Tank", new Color(0.34f, 0.38f, 0.40f), 0.45f, 0.1f),
                "LeadRed" => MaterialLibrary.Plain("M_Post_Red", new Color(0.50f, 0.03f, 0.02f), 0.4f),
                "LeadYellow" => MaterialLibrary.Plain("M_Post_Yellow", new Color(0.70f, 0.42f, 0.02f), 0.4f),
                "LeadBlue" => MaterialLibrary.Plain("M_Post_Blue", new Color(0.03f, 0.10f, 0.35f), 0.4f),
                _ => MaterialLibrary.Plain("M_Post_Rubber", new Color(0.02f, 0.02f, 0.022f), 0.3f),
            };

        // From far off: all posts of a cell in one shape of a few faces each. It lies inside the fine ones, so nothing is seen to change.
        static void FarPosts(WorldBuild build, IEnumerable<Post> posts, Transform root)
        {
            var shape = new Sticks();
            foreach (Post post in posts)
            {
                Vector3 At(float x, float y, float z) => post.Foot + post.Turn * new Vector3(x, y, z);
                float high = post.High ? 7.5f : 6.5f;
                shape.Stick(0, At(0f, -0.2f, 0f), At(0f, high - 0.01f, 0f), post.Turn * Vector3.right, 0.036f, 0.12f, 0.07f);
                for (int i = 0; i < ElectricPost.LowWires && post.Low; i++)
                {
                    System.Numerics.Vector3 wire = ElectricPost.Low(post.High, i);
                    shape.Stick(
                        1,
                        At(wire.X - 0.026f, wire.Y - 0.04f, 0f),
                        At(wire.X - 0.026f, wire.Y + 0.04f, 0f),
                        post.Turn * Vector3.right,
                        0.02f,
                        0.02f,
                        0.02f
                    );
                }

                foreach (System.Numerics.Vector3 wire in post.High ? ElectricPost.High : System.Array.Empty<System.Numerics.Vector3>())
                {
                    shape.Stick(
                        1,
                        At(wire.X, wire.Y - 0.3f, wire.Z),
                        At(wire.X, wire.Y - 0.01f, wire.Z),
                        post.Turn * Vector3.right,
                        0.06f,
                        0.06f,
                        0.025f
                    );
                    shape.Stick(
                        1,
                        At(0f, 6.9f, 0.09f),
                        At(wire.X, wire.Y - 0.3f, wire.Z),
                        post.Turn * Vector3.forward,
                        0.003f,
                        0.02f,
                        0.02f
                    );
                }
            }

            Mesh mesh = shape.Mesh();
            build.Meshes.Add(mesh, "Electric Posts");
            var go = new GameObject("Electric Posts from far");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var draw = go.AddComponent<MeshRenderer>();
            draw.sharedMaterials = new[] { Look("Concrete"), Look("Porcelain") };
            draw.shadowCastingMode = ShadowCastingMode.On;
            SeenUpTo(go, draw, FarTo);
        }

        /// <summary>One for every piece of road with low wires: behind the line, as near to the middle of the piece as there is room.</summary>
        static int Transformers(WorldBuild build, List<Post> posts, WireMesh wires, Transform root)
        {
            int set = 0;
            var waiting = posts.Where(p => p.Own && p.Low && p.High).ToList();
            while (waiting.Count > 0)
            {
                List<Post> piece = Piece(waiting);
                waiting.RemoveAll(piece.Contains);
                Vector3 middle = piece.Aggregate(Vector3.zero, (sum, p) => sum + p.Foot) / piece.Count;
                foreach (Post post in piece.OrderBy(p => Vector3.Distance(p.Foot, middle)))
                {
                    if (Room(build, post, out Vector3 at))
                    {
                        Transformer(post, at, wires, root);
                        set++;
                        break;
                    }
                }
            }

            return set;
        }

        // All that hang together, from one to the next.
        static List<Post> Piece(List<Post> of)
        {
            var piece = new List<Post> { of[0] };
            for (int i = 0; i < piece.Count; i++)
            {
                piece.AddRange(of.Where(p => !piece.Contains(p) && Vector3.Distance(p.Foot, piece[i].Foot) < JoinsWithin).ToList());
            }

            return piece;
        }

        static bool Room(WorldBuild build, Post post, out Vector3 at)
        {
            foreach (float along in new[] { 5f, -5f, 9f, -9f, 13f, -13f })
            {
                foreach (float behind in new[] { 1.2f, 2f, 3.5f })
                {
                    Vector3 p = post.Foot + post.Way * along - post.Road * behind;
                    var q = new Vector2(p.x, p.z);
                    bool free =
                        build.Owns(q)
                        && !Roadside.Beside(build, -1, q, 1.2f)
                        && build.WaterNear.Distance(q) > 6f
                        && !StreetLamps.InAGateway(build, q)
                        && !UnderAnAwning(build, q)
                        && FestivalGround.Floor(q, post.Foot.y, out p)
                        && Mathf.Abs(p.y - post.Foot.y) < 0.7f
                        && !Physics.CheckBox(
                            p + Vector3.up * 4.3f,
                            new Vector3(1.95f, 3.9f, 1.0f),
                            Quaternion.LookRotation(post.Road),
                            ~0,
                            QueryTriggerInteraction.Ignore
                        );
                    at = p;
                    if (free)
                    {
                        return true;
                    }
                }
            }

            at = default;
            return false;
        }

        static void Transformer(Post post, Vector3 at, WireMesh wires, Transform root)
        {
            Quaternion turn = Quaternion.LookRotation(post.Road);
            GameObject go = Model("Transformer", at, turn, root);
            go.name = "Transformer";
            var body = go.AddComponent<BoxCollider>();
            body.center = Vector3.up * 3.75f;
            body.size = new Vector3(3.2f, 7.5f, 0.55f);
            var fence = go.AddComponent<BoxCollider>();
            fence.center = Vector3.up * 0.85f;
            fence.size = new Vector3(3.75f, 1.8f, 1.85f);
            Physics.SyncTransforms();
            Vector3 On(float x, float y, float z) => at + turn * new Vector3(x, y, z);
            bool turned = Vector3.Dot(turn * Vector3.right, post.Turn * Vector3.right) < 0f;
            for (int i = 0; i < 3; i++)
            {
                System.Numerics.Vector3 end = ElectricPost.AtTheTransformer[i];
                wires.Hang(post.Wire(ElectricPost.High[turned ? 2 - i : i]), On(end.X, end.Y, end.Z), WireMesh.Bare);
            }

            // The covered leads go up one of its posts and over to the reels; that of the lamps too.
            float side = Vector3.Dot(post.Foot - at, turn * Vector3.right) < 0f ? -1f : 1f;
            for (int i = 0; i < ElectricPost.LowWires; i++)
            {
                Vector3 top = On(side * (1.56f + i * 0.02f), 5.4f - i * 0.05f, 0.12f);
                wires.Hang(On(side * (1.56f + i * 0.02f), 1.2f, 0.12f), top, WireMesh.Covered);
                wires.Hang(top, post.Wire(ElectricPost.Low(true, i)), WireMesh.Covered);
            }
        }

        /// <summary>Square bars, in two materials.</summary>
        sealed class Sticks
        {
            readonly List<Vector3> _points = new List<Vector3>();
            readonly List<Vector2> _places = new List<Vector2>();
            readonly List<int>[] _index = { new List<int>(), new List<int>() };

            /// <param name="across">The way of its thickness.</param>
            /// <param name="foot">Half its breadth below.</param>
            /// <param name="top">And above.</param>
            public void Stick(int of, Vector3 from, Vector3 to, Vector3 across, float half, float foot, float top)
            {
                Vector3 other = Vector3.Cross((to - from).normalized, across).normalized;
                float length = Vector3.Distance(from, to);
                for (int i = 0; i < 4; i++)
                {
                    (float x, float z) a = s_corners[i];
                    (float x, float z) b = s_corners[(i + 1) % 4];
                    int o = _points.Count;
                    _points.Add(from + across * (a.x * half) + other * (a.z * foot));
                    _points.Add(from + across * (b.x * half) + other * (b.z * foot));
                    _points.Add(to + across * (b.x * half) + other * (b.z * top));
                    _points.Add(to + across * (a.x * half) + other * (a.z * top));
                    _places.AddRange(new[] { Vector2.zero, Vector2.right * 0.2f, new Vector2(0.2f, length), new Vector2(0f, length) });
                    Vector3 out_ = across * (a.x + b.x) + other * (a.z + b.z);
                    bool right = Vector3.Dot(Vector3.Cross(_points[o + 1] - _points[o], _points[o + 2] - _points[o]), out_) > 0f;
                    _index[of].AddRange(right ? new[] { o, o + 1, o + 2, o, o + 2, o + 3 } : new[] { o, o + 2, o + 1, o, o + 3, o + 2 });
                }
            }

            static readonly (float, float)[] s_corners = { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) };

            public Mesh Mesh()
            {
                var mesh = new Mesh { indexFormat = IndexFormat.UInt32, subMeshCount = 2 };
                mesh.SetVertices(_points);
                mesh.SetUVs(0, _places);
                mesh.SetTriangles(_index[0], 0);
                mesh.SetTriangles(_index[1], 1);
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
