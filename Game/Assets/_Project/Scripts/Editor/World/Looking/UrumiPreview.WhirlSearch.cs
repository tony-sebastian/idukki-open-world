using Idukki.Combat;
using Idukki.Rules.Combat;
using OpenWorld.Core;
using OpenWorld.Rules.Combat;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class UrumiPreview
    {
        sealed class WhirlSearch
        {
            GameObject _person;
            Animator _animator;
            UrumiRig _rig;
            System.Diagnostics.Stopwatch _clock;
            System.Random _rnd;
            System.Collections.Generic.List<(float score, string say, UrumiWheels w)> _all;

            public void Run()
            {
                Prepare();
                TryMany();
            }

            void Prepare()
            {
                CharacterPreview.Stage(out _person, out Camera _);
                _animator = _person.GetComponent<Animator>();
                _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                _animator.Rebind();
                _animator.Update(0f);
                _animator.CrossFadeInFixedTime("Guard", 0f, 0);
                _animator.Update(0.5f);
                _rig = new UrumiRig(_animator, _person.transform);
                _clock = System.Diagnostics.Stopwatch.StartNew();
                _rnd = new System.Random(7);
                _all = new System.Collections.Generic.List<(float score, string say, UrumiWheels w)>();
            }

            void TryMany()
            {
                while (_clock.Elapsed.TotalSeconds < 170)
                {
                    Keep(
                        new UrumiWheels
                        {
                            Lean = R(0.4f, 1.3f),
                            Right = R(0.05f, 0.45f),
                            Left = R(-0.45f, -0.2f),
                            High = R(0f, 0.55f),
                            Ahead = R(0.1f, 0.42f),
                            Radius = R(0.12f, 0.30f),
                            Lead = R(0.6f, 1.9f),
                            Way = _rnd.Next(2) * 2 - 1,
                            Rate = R(1.0f, 2.1f),
                        }
                    );
                }

                while (_clock.Elapsed.TotalSeconds < 330)
                {
                    _all.Sort((a, b) => b.score.CompareTo(a.score));
                    UrumiWheels w = _all[_rnd.Next(8)].w;
                    float k = 0.12f;
                    w.Lean += R(-k, k) * 1.5f;
                    w.Right += R(-k, k) * 0.6f;
                    w.Left += R(-k, k) * 0.6f;
                    w.High += R(-k, k) * 0.6f;
                    w.Ahead += R(-k, k) * 0.5f;
                    w.Radius = Mathf.Clamp(w.Radius + R(-k, k) * 0.4f, 0.03f, 0.3f);
                    w.Lead += R(-k, k) * 2f;
                    w.Rate = Mathf.Clamp(w.Rate + R(-k, k), 1.0f, 2.0f);
                    w.Left = Mathf.Min(w.Left, -0.2f);
                    w.Lean = Mathf.Abs(w.Lean) < 0.4f ? 0.4f : w.Lean;
                    Keep(w);
                } // over to his left too, or it is only a wheel on the right
                _all.Sort((a, b) => b.score.CompareTo(a.score));
                for (int i = 0; i < 12; i++)
                {
                    var (score, say, w) = _all[i];
                    Debug.Log(
                        $"IDUKKI_WHIRL {score:0.00} {say} | {w.Lean:0.00}f, {w.Right:0.00}f, {w.Left:0.00}f, {w.High:0.00}f, {w.Ahead:0.00}f, "
                            + $"{w.Radius:0.00}f, {w.Lead:0.00}f, {w.Way:0}f, {w.Rate:0.00}f"
                    );
                }
                Debug.Log($"IDUKKI_WHIRL {_all.Count} tried");
            }

            float R(float a, float b) => Mathf.Lerp(a, b, (float)_rnd.NextDouble());

            (float, string) Try(UrumiWheels w)
            {
                var blade = new SteelRibbon();
                bool begun = false;
                float open = 0f;
                float speed = 0f;
                float least = 9f;
                int n = 0;
                int touch = 0;
                const float dt = 1f / 60f;
                for (float t = 0f; t < 4f; t += dt)
                {
                    _animator.Update(0f);
                    _animator.Play("Guard", 0, 0.3f);
                    _animator.Update(0f);
                    _person.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    BladeGrip g = _rig.Pose(UrumiForm.Whirl(t * w.Rate, w), 1f, dt);
                    blade.Posts.Clear();
                    _rig.Own(blade.Posts);
                    if (!begun)
                    {
                        blade.Begin(g);
                        begun = true;
                    }
                    blade.Move(g, dt);
                    if (t < 1.2f)
                    {
                        continue;
                    }

                    float o = (blade.At[SteelRibbon.Nodes - 1] - blade.At[0]).Length() / SteelRibbon.Length;
                    open += o;
                    least = Mathf.Min(least, o);
                    speed += blade.TipSpeed;
                    n++;
                    foreach (BladePost p in blade.Posts)
                    {
                        for (int i = 4; i < SteelRibbon.Nodes; i++)
                        {
                            Vector3 ab = (p.B - p.A).ToEngine();
                            Vector3 off = (blade.At[i] - p.A).ToEngine();
                            if ((off - ab * Mathf.Clamp01(Vector3.Dot(off, ab) / ab.sqrMagnitude)).magnitude < p.Radius + 0.004f)
                            {
                                touch++;
                                i = 99;
                            }
                        }
                    }
                }
                float share = touch / (float)n;
                return (
                    open / n + least * 0.4f - share * 0.8f + Mathf.Min(1f, speed / n / 16f) * 0.25f,
                    $"open {open / n:0.00} least {least:0.00} touching {share:0.00} tip {speed / n:0} m/s"
                );
            }

            void Keep(UrumiWheels w)
            {
                var (score, say) = Try(w);
                _all.Add((score, say, w));
            }
        }
    }
}
