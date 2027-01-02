using System.Collections.Generic;
using System.Linq;
using Idukki.Rules.World;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class ElectricLines
    {
        /// <summary>
        /// A covered wire from a post to every shop and house: from the nearest whose way is clear. Where none is, a post of its own is set between, with the
        /// two wires a house needs.
        /// </summary>
        sealed class Drops
        {
            const int Rounds = 3; // posts of their own, one behind another
            const float Between = 42f;
            const int Phase = 0;
            const int Neutral = ElectricPost.LowWires - 1;
            static readonly float[] s_turns = { 0f, 35f, -35f, 70f, -70f, 110f, -110f };

            readonly WorldBuild _build;
            readonly List<Post> _posts;
            readonly WireMesh _wires;

            public Drops(WorldBuild build, List<Post> posts, WireMesh wires)
            {
                _build = build;
                _posts = posts;
                _wires = wires;
            }

            public (int fed, int left) Run()
            {
                var waiting = _build.Sites.Where(s => _build.Owns(s.P)).ToList();
                int all = waiting.Count;
                waiting.RemoveAll(Feed);
                for (int round = 0; round < Rounds && waiting.Count > 0; round++)
                {
                    var added = new List<Post>();
                    foreach (BuildingFactory.Site site in waiting)
                    {
                        if (!added.Any(p => Flat(p.Foot, site.P) < 25f) && OwnPost(site) is { } post)
                        {
                            added.Add(post);
                            _posts.Add(post);
                        }
                    }

                    waiting.RemoveAll(Feed);
                }

                foreach (BuildingFactory.Site home in waiting.Where(s => s.Home.HasValue))
                {
                    Debug.LogWarning($"IDUKKI_WARN no wire reaches {home.Home.Value.Name} at {home.P}");
                }

                return (all - waiting.Count, waiting.Count);
            }

            static float Flat(Vector3 a, Vector2 b) => Vector2.Distance(new Vector2(a.x, a.z), b);

            static float Half(BuildingFactory.Site site) => Mathf.Max(site.Width, site.Depth) * 0.5f;

            List<Post> Nearest(Vector2 p, float reach) =>
                _posts.Where(k => k.Own && k.Low && Flat(k.Foot, p) < reach).OrderBy(k => Flat(k.Foot, p)).ToList();

            static Vector3 InHisYard(BuildingFactory.Site home, Vector3 at) =>
                Quaternion.Euler(0f, -home.Yaw, 0f) * new Vector3(at.x - home.P.x, 0f, at.z - home.P.y);

            static bool BesideTheYard(BuildingFactory.Site home, Vector3 at) =>
                Mathf.Abs(InHisYard(home, at).x) > HomeFactory.HalfWidth + 0.6f && Mathf.Abs(InHisYard(home, at).z) < 13f;

            // His houses are built after the squares, so no ray finds their walls: the wire goes to the gable, by the measures of the model.
            bool FeedHome(BuildingFactory.Site home)
            {
                foreach (Post post in Nearest(home.P, ElectricPost.ToAHouse).Where(p => BesideTheYard(home, p.Foot)))
                {
                    Vector3 from = post.Wire(ElectricPost.Low(post.High, Neutral));
                    var gable = new Vector3(Mathf.Sign(InHisYard(home, post.Foot).x) * 4.56f, 3.5f, 0f);
                    Vector3 at = new Vector3(home.P.x, home.PadHeight, home.P.y) + Quaternion.Euler(0f, home.Yaw, 0f) * gable;
                    if (Above(post, from, at) && !Physics.Linecast(from, at, ~0, QueryTriggerInteraction.Ignore))
                    {
                        _wires.Hang(from, at, WireMesh.Covered);
                        return true;
                    }
                }

                return false;
            }

            bool Feed(BuildingFactory.Site site)
            {
                if (site.Home.HasValue)
                {
                    return FeedHome(site);
                }

                foreach (Post post in Nearest(site.P, ElectricPost.ToAHouse + Half(site)))
                {
                    Vector3 from = post.Wire(ElectricPost.Low(post.High, Neutral));
                    foreach (float under in new[] { 0.5f, 0.9f, 0.2f })
                    {
                        float height = site.PadHeight + Mathf.Max(1, site.Storeys) * 3f - under;
                        if (Wall(site, from, height, out Vector3 at) && Above(post, from, at))
                        {
                            _wires.Hang(from, at, WireMesh.Covered);
                            return true;
                        }
                    }
                }

                return false;
            }

            // Where the wire meets the wall, and that nothing stands in its way.
            static bool Wall(BuildingFactory.Site site, Vector3 from, float height, out Vector3 at)
            {
                var start = new Vector3(from.x, height, from.z);
                Vector3 way = new Vector3(site.P.x, height, site.P.y) - start;
                at = default;
                if (!Physics.Raycast(start, way.normalized, out RaycastHit hit, way.magnitude, ~0, QueryTriggerInteraction.Ignore))
                {
                    return false;
                }

                at = hit.point + hit.normal * 0.06f;
                float near = Half(site) * 1.5f;
                bool his = Flat(at, site.P) < near && at.y > site.PadHeight + 2.1f && !(hit.collider is TerrainCollider);
                if (!his || !Physics.Linecast(from, at, out RaycastHit eaves, ~0, QueryTriggerInteraction.Ignore))
                {
                    return his;
                }

                // A tiled roof reaches over the wall: then the wire is held at its edge.
                at = eaves.point + eaves.normal * 0.05f;
                return Flat(at, site.P) < near && at.y > site.PadHeight + 2.1f && !(eaves.collider is TerrainCollider);
            }

            // Over the road a lorry must pass under it.
            static bool Above(Post post, Vector3 from, Vector3 to)
            {
                bool crosses = Vector3.Dot(to - post.Foot, post.Road) > 1f && post.High;
                float span = Vector3.Distance(from, to);
                return !crosses || Mathf.Min(from.y, to.y) - ElectricPost.Sag(span) > post.Foot.y + 3.7f;
            }

            Post OwnPost(BuildingFactory.Site site)
            {
                foreach (Post from in Nearest(site.P, Between + 30f).Take(4))
                {
                    Vector3 home = new Vector3(site.P.x, from.Foot.y, site.P.y);
                    Vector3 way = (from.Foot - home).normalized;
                    foreach (float turn in s_turns)
                    {
                        Vector3 out_ = Quaternion.Euler(0f, turn, 0f) * way;
                        foreach (float beyond in new[] { 3.5f, 9f, 16f })
                        {
                            Vector3 at = home + out_ * (Half(site) + beyond);
                            if (
                                Flat(from.Foot, new Vector2(at.x, at.z)) < Between
                                && (!site.Home.HasValue || BesideTheYard(site, at))
                                && Stands(at, site.PadHeight, out Vector3 foot)
                            )
                            {
                                Vector3 along = foot - from.Foot;
                                along.y = 0f;
                                var post = new Post
                                {
                                    Foot = foot,
                                    Way = along.normalized,
                                    Road = -out_,
                                    Own = true,
                                    Low = true,
                                };
                                if (Clear(from, post))
                                {
                                    _wires.Hang(
                                        from.Wire(ElectricPost.Low(from.High, Phase)),
                                        post.Wire(ElectricPost.Low(false, Phase)),
                                        WireMesh.Bare
                                    );
                                    _wires.Hang(
                                        from.Wire(ElectricPost.Low(from.High, Neutral)),
                                        post.Wire(ElectricPost.Low(false, Neutral)),
                                        WireMesh.Bare
                                    );
                                    return post;
                                }
                            }
                        }
                    }
                }

                return null;
            }

            static bool Clear(Post a, Post b) =>
                !Physics.Linecast(
                    a.Wire(ElectricPost.Low(a.High, Phase)),
                    b.Wire(ElectricPost.Low(false, Phase)),
                    ~0,
                    QueryTriggerInteraction.Ignore
                )
                && !Physics.Linecast(
                    a.Wire(ElectricPost.Low(a.High, Neutral)),
                    b.Wire(ElectricPost.Low(false, Neutral)),
                    ~0,
                    QueryTriggerInteraction.Ignore
                );

            bool Stands(Vector3 at, float near, out Vector3 foot)
            {
                var q = new Vector2(at.x, at.z);
                foot = default;
                return _build.Owns(q)
                    && !Roadside.Beside(_build, -1, q, 1f)
                    && _build.WaterNear.Distance(q) > 5f
                    && !StreetLamps.InAGateway(_build, q)
                    && !UnderAnAwning(_build, q)
                    && FestivalGround.Floor(q, Mathf.Lerp(near, _build.Ground.Sample(q), 0.5f), out foot)
                    && FestivalGround.Clear(foot, 0.25f, 6.6f)
                    && _posts.All(p => Flat(p.Foot, q) > 6f)
                    && !_build.Sites.Any(s => s.Home.HasValue && Flat(at, s.P) < 15f && !BesideTheYard(s, at));
            }
        }
    }
}
