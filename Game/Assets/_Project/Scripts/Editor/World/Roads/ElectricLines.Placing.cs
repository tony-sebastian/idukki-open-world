using System.Collections.Generic;
using System.Linq;
using Idukki.Planning;
using OpenWorld.Rules.World;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class ElectricLines
    {
        /// <summary>Finds the places of the posts along one road.</summary>
        sealed class Placing
        {
            const float Out = 1.0f; // from the edge of the tar
            static readonly float[] s_shifts = { 0f, 3f, -3f, 6f, -6f };
            static readonly float[] s_further = { 0f, 0.7f, 1.5f };

            readonly WorldBuild _build;
            readonly Run _road;
            readonly int _number;
            readonly float[] _way; // metres of the road at each of its points
            readonly List<(Vector2 at, float reach)> _villages;
            int _side = 1;

            public Placing(WorldBuild build, Run road)
            {
                _build = build;
                _road = road;
                _number = build.Roads.IndexOf(road);
                _villages = build.Plan.Villages.ConvertAll(v => (build.Local(v.at), Mathf.Min(v.reach, LampReach)));
                _way = new float[road.Count];
                _way[0] = road.Gone;
                for (int i = 1; i < road.Count; i++)
                {
                    _way[i] = _way[i - 1] + Vector2.Distance(road.P[i], road.P[i - 1]);
                }
            }

            public List<Post> Run()
            {
                var line = new List<Post>();
                foreach (int slot in ElectricPost.Slots(_way[0], _way[^1], at => Near(at, LowBeyond)))
                {
                    if (Find(slot * ElectricPost.Slot) is { } post)
                    {
                        line.Add(post);
                    }
                }

                for (int i = 0; i < line.Count; i++)
                {
                    Vector3 way = line[Mathf.Min(i + 1, line.Count - 1)].Foot - line[Mathf.Max(i - 1, 0)].Foot;
                    way.y = 0f;
                    line[i].Way = way.sqrMagnitude > 1f ? way.normalized : line[i].Way;
                }

                return line;
            }

            bool Near(float at, float beyond)
            {
                int i = System.Array.BinarySearch(_way, at);
                Vector2 p = _road.P[Mathf.Clamp(i < 0 ? ~i : i, 0, _road.Count - 1)];
                return _villages.Any(v => Vector2.Distance(p, v.at) < v.reach + beyond);
            }

            Post Find(float at)
            {
                foreach (int side in new[] { _side, -_side })
                {
                    foreach (float further in s_further)
                    {
                        foreach (float shift in s_shifts)
                        {
                            if (Try(at + shift, side, further) is { } post)
                            {
                                _side = side;
                                post.Low = Near(at, LowBeyond) || Houses(post.Foot);
                                post.Lamp = Near(at, 0f);
                                return post;
                            }
                        }
                    }
                }

                return null;
            }

            // Houses outside a village have low wires along their piece of road too.
            bool Houses(Vector3 foot) => _build.Sites.Any(s => Vector2.Distance(s.P, new Vector2(foot.x, foot.z)) < LowToHouses);

            Post Try(float at, int side, float further)
            {
                if (at <= _way[1] || at >= _way[^2])
                {
                    return null;
                }

                int i = System.Array.BinarySearch(_way, at);
                i = Mathf.Clamp(i < 0 ? ~i : i, 1, _road.Count - 1);
                float t = Mathf.InverseLerp(_way[i - 1], _way[i], at);
                Vector2 p = Vector2.Lerp(_road.P[i - 1], _road.P[i], t);
                float h = Mathf.Lerp(_road.H[i - 1], _road.H[i], t);
                Vector2 way = (_road.P[i] - _road.P[i - 1]).normalized;
                Vector2 out_ = new Vector2(way.y, -way.x) * side;
                Vector2 q = p + out_ * (_road.Way.width * 0.5f + Out + further);
                bool own = _build.Owns(q);
                if (!Stands(q, h, own, out float foot))
                {
                    return null;
                }

                return new Post
                {
                    Foot = new Vector3(q.x, foot, q.y),
                    Way = new Vector3(way.x, 0f, way.y),
                    Road = new Vector3(-out_.x, 0f, -out_.y),
                    At = at,
                    High = true,
                    Own = own,
                };
            }

            // In another square nothing is built yet when this one is: there only what the plan knows is asked, here the things themselves as well.
            bool Stands(Vector2 q, float road, bool own, out float foot)
            {
                foot = Mathf.Min(_build.Ground.Sample(q), road + 0.3f);
                bool taken =
                    Mathf.Abs(foot - road) > 1.6f
                    || Roadside.Beside(_build, _number, q, 1f)
                    || _build.WaterNear.Distance(q) < 5f
                    || _build.SignNear.Distance(q) < 2f
                    || StreetLamps.InAGateway(_build, q)
                    || UnderAnAwning(_build, q);
                if (taken || !own)
                {
                    return !taken;
                }

                if (!FestivalGround.Floor(q, road, out Vector3 floor) || Mathf.Abs(floor.y - road) > 1.6f)
                {
                    return false;
                }

                foot = floor.y;
                return FestivalGround.Clear(floor, 0.22f, 4f) && FestivalGround.Clear(floor + Vector3.up * 3.6f, 0.75f, 4.8f);
            }
        }
    }
}
