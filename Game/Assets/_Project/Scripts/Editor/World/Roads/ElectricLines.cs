using System.Collections.Generic;
using System.Linq;
using Idukki.Planning;
using OpenWorld.Rules.World;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Current for the villages (owner, 2027-01-01): posts of the electricity board along every road that buses use, 11,000 volts on top from village to
    /// village, a transformer in each, and from there low wires to shops, houses and the street lamps, which hang on the same posts. How posts and wires are
    /// made: Rules/World/ElectricPost and Tools/threejs/models/electric_post.js.
    /// </summary>
    public static partial class ElectricLines
    {
        const float LampReach = 150f;
        const float LowToHouses = 85f;
        const float JoinsWithin = 60f;
        const float Awning = 2.35f; // from the front of a shop, and a hand's breadth more (BuildingFactory.ShopShape)
        const float LowBeyond = 60f; // the low wires go on so far behind the last lamp

        /// <summary>A post as it stands.</summary>
        sealed class Post
        {
            public Vector3 Foot { get; set; }

            /// <summary>Along the line.</summary>
            public Vector3 Way { get; set; }

            /// <summary>To the road.</summary>
            public Vector3 Road { get; set; }
            public float At { get; set; }
            public bool High { get; set; }
            public bool Low { get; set; }
            public bool Lamp { get; set; }

            /// <summary>It stands in this square; if not, only the wire to it is this square's.</summary>
            public bool Own { get; set; }

            // The side of the low wires is away from the road; the model has it on its right.
            public Quaternion Turn => Quaternion.LookRotation(Vector3.Dot(Vector3.Cross(Vector3.up, Way), Road) < 0f ? Way : -Way);

            public Vector3 Wire(System.Numerics.Vector3 on) => Foot + Turn * new Vector3(on.X, on.Y, on.Z);
        }

        /// <summary>A shop's tin awning reaches out over its steps and nothing in it can be touched: a post once stood through one.</summary>
        static bool UnderAnAwning(WorldBuild build, Vector2 q) =>
            build.Sites.Any(s =>
            {
                if (!s.Shop || (q - s.P).sqrMagnitude > 900f)
                {
                    return false;
                }

                Vector3 from = Quaternion.Euler(0f, -s.Yaw, 0f) * new Vector3(q.x - s.P.x, 0f, q.y - s.P.y);
                return Mathf.Abs(from.x) < s.Width * 0.5f + 0.4f && from.z > 0f && from.z < s.Depth * 0.5f + Awning;
            });

        /// <summary>Puts all of it into a square, its street lamps as well.</summary>
        public static void Create(WorldBuild build)
        {
            Physics.SyncTransforms();
            var posts = new List<Post>();
            var wires = new WireMesh();
            foreach (Run road in build.Roads.Where(r => WorldBuild.Paved(r) && r.Way.width >= 4.4f))
            {
                List<Post> line = new Placing(build, road).Run();
                String(line, wires);
                Join(line, posts, wires);
                posts.AddRange(line);
            }

            if (posts.Count == 0)
            {
                return;
            }

            Transform root = new GameObject("Electric Lines").transform;
            int transformers = Transformers(build, posts, wires, root);
            (int fed, int left) = new Drops(build, posts, wires).Run();
            Stand(build, posts.Where(p => p.Own).ToList(), root);
            wires.Put(build, root);
            KeepTreesAway(build, posts);
            int lamps = posts.Count(p => p.Own && p.Lamp);
            Debug.Log(
                $"IDUKKI_ELECTRIC {build.SceneName}: {posts.Count(p => p.Own)} posts, {lamps} lamps, {transformers} transformers, "
                    + $"{fed} buildings fed, {left} not, {wires.Spans} wires"
            );
        }

        static void String(List<Post> line, WireMesh wires)
        {
            for (int i = 0; i + 1 < line.Count; i++)
            {
                Post a = line[i];
                Post b = line[i + 1];
                if (!a.Own || Vector3.Distance(a.Foot, b.Foot) > ElectricPost.Furthest)
                {
                    continue; // the square in which a wire begins has it
                }

                Connect(a, b, wires, a.High && b.High, a.Low && b.Low);
            }
        }

        // A road that branches off has its current from the one it leaves.
        static void Join(List<Post> line, List<Post> others, WireMesh wires)
        {
            foreach (Post end in line.Count > 1 ? new[] { line[0], line[^1] } : line.ToArray())
            {
                Post near = others.Where(p => p.High).OrderBy(p => Vector3.Distance(p.Foot, end.Foot)).FirstOrDefault();
                if (end.Own && near != null && Vector3.Distance(near.Foot, end.Foot) < JoinsWithin)
                {
                    Connect(end, near, wires, true, end.Low && near.Low);
                }
            }
        }

        static void Connect(Post a, Post b, WireMesh wires, bool high, bool low)
        {
            bool turned = Vector3.Dot(a.Turn * Vector3.right, b.Turn * Vector3.right) < 0f; // the line crosses the road
            for (int i = 0; high && i < 3; i++)
            {
                wires.Hang(a.Wire(ElectricPost.High[i]), b.Wire(ElectricPost.High[turned ? 2 - i : i]), WireMesh.Bare);
            }

            for (int i = 0; low && i < ElectricPost.LowWires; i++)
            {
                wires.Hang(a.Wire(ElectricPost.Low(a.High, i)), b.Wire(ElectricPost.Low(b.High, i)), WireMesh.Bare);
            }
        }

        static void KeepTreesAway(WorldBuild build, List<Post> posts)
        {
            foreach (Post post in posts)
            {
                for (float along = -24f; along <= 24f; along += 4f)
                {
                    Vector3 at = post.Foot + post.Way * along;
                    build.SignNear.Stamp(new Vector2(at.x, at.z), 9f, 1f);
                }
            }
        }
    }
}
