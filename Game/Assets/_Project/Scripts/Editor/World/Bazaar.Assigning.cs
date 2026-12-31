using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class Bazaar
    {
        sealed class Assigning
        {
            readonly WorldBuild _build;
            List<int> _shops;
            List<(Vector2 at, int trade)> _known;

            public Assigning(WorldBuild build)
            {
                _build = build;
            }

            public void Run()
            {
                if (!KnowTheMap())
                {
                    return;
                }
                GiveTrades();
                OpenShops();
            }

            bool KnowTheMap()
            {
                _shops = Enumerable.Range(0, _build.Sites.Count).Where(i => _build.Sites[i].Shop).ToList();
                if (_shops.Count == 0)
                {
                    return false;
                }
                _known = new List<(Vector2 at, int trade)>();
                foreach (Place q in _build.Plan.Region.places)
                {
                    if (Known(q.kind) is var k && k >= 0)
                    {
                        _known.Add((_build.Local(new Vector2(q.x, q.z)), k));
                    }
                }

                return true;
            }

            void GiveTrades()
            {
                foreach (var place in _shops.GroupBy(i => Centre(_build.Sites[i].P)).OrderBy(g => g.Key.x).ThenBy(g => g.Key.y))
                {
                    var rnd = new System.Random(Seed(place.Key));
                    var village = Village(place.Key);
                    bool town = village.reach > 400f;
                    int more = More[new System.Random(Seed(village.at)).Next(More.Length)];
                    List<int> Shuffled(IEnumerable<int> of) => of.OrderBy(_ => rnd.Next()).ToList();
                    List<int> Deal()
                    {
                        List<int> first = Shuffled(Always);
                        List<int> rest = Shuffled(Often.Concat(town ? InTowns : InVillages).Distinct());
                        first.Remove(0);
                        first.InsertRange(rnd.Next(1, 3), rest.Take(2));
                        first.Insert(rnd.Next(2), 0);
                        rest = rest.Skip(2).ToList();
                        rest.Insert(rnd.Next(Mathf.Min(4, rest.Count)), more);
                        rest.Insert(rnd.Next(rest.Count), more);
                        return first.Concat(rest).ToList();
                    }
                    List<int> deck = Deal();
                    int next = 0;
                    int last = -1;
                    foreach (int i in place.OrderBy(i => Vector2.Distance(_build.Sites[i].P + _build.Shift, place.Key)))
                    {
                        BuildingFactory.Site s = _build.Sites[i];
                        s.Trades = new int[Units(s.Width)];
                        for (int u = 0; u < s.Trades.Length; u++)
                        {
                            if (next >= deck.Count)
                            {
                                deck = Deal();
                                next = 0;
                            }
                            int t = deck[next++];
                            if (t == last && next < deck.Count)
                            {
                                (t, deck[next]) = (deck[next], t);
                            }

                            s.Trades[u] = last = t;
                        }
                        foreach (var (at, trade) in _known)
                        {
                            if (Vector2.Distance(at, s.P) < OnTheMap && !s.Trades.Contains(trade))
                            {
                                s.Trades[0] = trade;
                                break;
                            }
                        }

                        _build.Sites[i] = s;
                    }
                }
            }

            void OpenShops()
            {
                // Open: most of those near the middle. Every open shop has somebody in it, so there is a limit to how many there are in a square.
                int open = 0;
                foreach (
                    int i in _shops.OrderBy(i =>
                    {
                        Vector2 w = _build.Sites[i].P + _build.Shift;
                        var v = Village(w);
                        return Vector2.Distance(v.at, w) / v.reach;
                    })
                )
                {
                    BuildingFactory.Site s = _build.Sites[i];
                    for (int u = 0; u < s.Trades.Length && open < MostOpen; u++)
                    {
                        if (Always.Contains(s.Trades[u]) || new System.Random(s.Seed ^ (u * 7919)).Next(100) < 78)
                        {
                            s.Open |= 1 << u;
                            open++;
                        }
                    }

                    _build.Sites[i] = s;
                }
            }

            static int Seed(Vector2 at) => Mathf.RoundToInt(at.x) * 73856093 ^ Mathf.RoundToInt(at.y) * 19349663;

            (Vector2 at, float reach, string name) Village(Vector2 world) =>
                _build.Plan.Villages.OrderBy(v => Vector2.Distance(v.at, world) / v.reach).First();

            // The junction a shop stands by, or the middle of its village.
            Vector2 Centre(Vector2 p)
            {
                Vector2 best = Village(p + _build.Shift).at;
                float near = NearJunction;
                foreach (Junction j in _build.Junctions)
                {
                    if (j.Nodes.Count > 0 && Vector2.Distance(j.P, p) is var d && d < near)
                    {
                        near = d;
                        best = j.P + _build.Shift;
                    }
                }

                return new Vector2(Mathf.Round(best.x), Mathf.Round(best.y));
            }
        }
    }
}
