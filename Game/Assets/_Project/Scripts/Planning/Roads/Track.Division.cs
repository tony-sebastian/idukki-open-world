using UnityEngine;

namespace Idukki.Planning
{
    public sealed partial class Track
    {
        sealed class Division
        {
            readonly Track _track;

            public Division(Track track)
            {
                _track = track;
            }

            public void Run()
            {
                Walk();
            }

            void Walk()
            {
                var rnd = new System.Random(Seed);
                float at = 12f;
                _track.Stretches.Add(
                    new Stretch
                    {
                        What = Kind.Earth,
                        From = 0f,
                        To = at,
                    }
                );
                Kind before = Kind.Earth;
                int turn = 0;
                Kind[] steep = { Kind.Ledges, Kind.Loose, Kind.Ruts, Kind.Rocks };
                Kind[] gentle = { Kind.Mud, Kind.Holes, Kind.Roots, Kind.Ruts };
                Kind[] middling = { Kind.Ruts, Kind.Rocks, Kind.Roots, Kind.Across, Kind.Holes };
                while (at < _track.Length - 14f)
                {
                    NextStretch(ref at, rnd, ref before, ref turn, steep, gentle, middling);
                }
                _track.Stretches.Add(
                    new Stretch
                    {
                        What = Kind.Earth,
                        From = at,
                        To = _track.Length,
                    }
                );
            }

            void NextStretch(ref float at, System.Random rnd, ref Kind before, ref int turn, Kind[] steep, Kind[] gentle, Kind[] middling)
            {
                float to = Mathf.Min(_track.Length - 12f, at + 30f + 34f * (float)rnd.NextDouble());
                int a = _track.Index(at);
                int b = _track.Index(to);
                int wet = -1;
                for (int i = a; i < b && wet < 0; i++)
                {
                    if (_track._ford.Contains(i))
                    {
                        wet = i;
                    }
                }

                if (wet >= 0 && _track.S[wet] - 6f > at + 8f)
                {
                    to = _track.S[wet] - 6f;
                    b = _track.Index(to);
                    wet = -1;
                }
                if (wet >= 0)
                {
                    to = EndOfTheFord(wet);
                    _track.Stretches.Add(
                        new Stretch
                        {
                            What = Kind.Ford,
                            From = at,
                            To = to,
                        }
                    );
                    before = Kind.Ford;
                    at = to;
                    return;
                }
                Kind what = ChooseKind(at, before, ref turn, steep, gentle, middling, to, a, b);

                _track.Stretches.Add(
                    new Stretch
                    {
                        What = what,
                        From = at,
                        To = to,
                    }
                );
                DigPools(rnd, at, to, what);

                before = what;
                at = to;
            }

            float EndOfTheFord(int wet)
            {
                float to;
                int e = wet;
                while (
                    e + 1 < _track.P.Count && (_track._ford.Contains(e + 1) || _track._ford.Contains(Mathf.Min(_track.P.Count - 1, e + 12)))
                )
                {
                    e++;
                }

                to = Mathf.Min(_track.Length - 12f, _track.S[e] + 6f);
                return to;
            }

            void DigPools(System.Random rnd, float at, float to, Kind what)
            {
                if (what == Kind.Mud)
                {
                    for (float s = at + 6f; s < to - 5f; s += 6f + 5f * (float)rnd.NextDouble())
                    {
                        _track.Pools.Add((s, ((float)rnd.NextDouble() - 0.5f) * 1.6f, 1.2f + 0.9f * (float)rnd.NextDouble()));
                    }
                }
            }

            Kind ChooseKind(float at, Kind before, ref int turn, Kind[] steep, Kind[] gentle, Kind[] middling, float to, int a, int b)
            {
                float grade = Mathf.Abs(_track.H[b] - _track.H[a]) / Mathf.Max(1f, to - at);
                Kind[] from =
                    grade > 0.20f ? steep
                    : grade < 0.09f ? gentle
                    : middling;
                Kind what = before;
                for (int k = 0; k < 6 && what == before; k++)
                {
                    what = from[turn++ % from.Length];
                }

                return what;
            }
        }
    }
}
