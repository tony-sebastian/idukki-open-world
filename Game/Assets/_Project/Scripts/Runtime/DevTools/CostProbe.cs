using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Idukki.Diagnostics;
using Idukki.Rendering;
using Idukki.Rules.Diagnostics;
using Idukki.Rules.Picture;
using Idukki.World;
using Unity.Profiling;
using UnityEngine;

namespace Idukki.DevTools
{
    /// <summary>
    /// What a picture costs on this device, and which part of the world costs it: it measures the view as it is, then leaves out one kind of
    /// thing after another. Started with "Measure this device" in Settings > Graphics, or with the start option -idukki-cost 1,4 (the levels
    /// to go through; 0: the game's own parts instead, with nothing drawn); it writes IDUKKI_COST lines to the log and
    /// keeps the table as a text file (<see cref="SavedFile"/>); on the screen is only how far it has come and where the file lies.
    /// </summary>
    public sealed class CostProbe : MonoBehaviour
    {
        const float Settles = 0.4f;
        const float Looks = 1f;

        readonly StringBuilder _table = new StringBuilder();
        readonly FrameTiming[] _timing = new FrameTiming[1];
        ProfilerRecorder _triangles;
        ProfilerRecorder _draws;
        ProfilerRecorder _garbage;
        List<int> _levels;
        PictureCost _last;
        float _wasted;
        int _lines;
        bool _done;
        string _news = "";

        /// <summary>Goes through the levels and shows what each costs.</summary>
        public static void Begin(IEnumerable<int> levels) =>
            new GameObject("Cost Probe").AddComponent<CostProbe>()._levels = levels.ToList();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            string asked = GameLog.After("-idukki-cost");
            if (asked != null)
            {
                Begin(asked.Split(',').Select(int.Parse).Select(l => l - 1));
            }
        }

        IEnumerator MeasureTheParts()
        {
            foreach ((string what, Action<bool> there) in CostParts.All().ToList())
            {
                yield return Measure(); // the street moves on: each part is held against the whole just before it
                PictureCost all = _last;
                there(false);
                yield return Measure();
                there(true);
                PictureCost costs = all.Less(_last);
                Say($"    {what}: {costs}");
            }
        }

        IEnumerator Start()
        {
            _triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            _draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            _garbage = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            yield return new WaitUntil(() => WorldStreamer.Instance && WorldStreamer.Instance.Settled);
            yield return new WaitForSecondsRealtime(2f);
            if (Application.isBatchMode)
            {
                Camera.main.targetTexture = new RenderTexture(1200, 540, 24); // without a window nothing is drawn by itself
            }

            QualityLevels levels = QualityLevels.Instance;
            int had = levels.Automatic ? -1 : (int)levels.Current;
            foreach (string line in CostHeading.Lines())
            {
                Say(line);
            }

            foreach (int level in _levels)
            {
                if (level < 0)
                {
                    yield return TheGameItself();
                    continue;
                }

                levels.Choose(level);
                yield return Measure();
                PictureCost all = _last;
                if (Application.isBatchMode)
                {
                    Keep("cost_" + (level + 1));
                }

                Say($"{QualityLevels.NameOf((QualityLevels.Level)level)}: {all}");
                Say($"    garbage {_wasted:0.0} KB a picture; {all.Limit}");
                yield return MeasureTheParts();
            }

            yield return EveryLevel(levels);
            levels.Choose(had);
            Say("Warmth after: " + Warmth.Now());
            _news =
                "Saved: "
                + SavedFile.Keep($"measure {System.DateTime.Now:yyyy-MM-dd HH.mm.ss} {CostHeading.Commit}.txt", _table.ToString())
                + "\n"
                + SavedFile.WhatAPressDoes;
            _done = true;
            Debug.Log("IDUKKI_COST done");
        }

        void Update()
        {
            if (!_done || UnityEngine.InputSystem.Pointer.current?.press.wasPressedThisFrame != true)
            {
                return;
            }

            SavedFile.ShowFolder();
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            _triangles.Dispose();
            _draws.Dispose();
            _garbage.Dispose();
        }

        void OnGUI()
        {
            var look = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.Max(11, Screen.height / 46),
                wordWrap = false,
            };
            GUI.Box(new Rect(Screen.width * 0.2f, Screen.height * 0.16f, Screen.width * 0.6f, Screen.height * 0.12f), _news, look);
        }

        IEnumerator EveryLevel(QualityLevels levels)
        {
            Say("Every level:");
            var all = new List<(string, PictureCost)>();
            foreach (QualityLevels.Level level in Enum.GetValues(typeof(QualityLevels.Level)))
            {
                levels.Choose((int)level);
                yield return new WaitForSecondsRealtime(1.5f);
                yield return Measure();
                all.Add((QualityLevels.NameOf(level), _last));
                Say($"    {QualityLevels.NameOf(level)}: {_last.Against(AutomaticLevel.AtLeast)}; drawn {CostHeading.Drawn()}");
            }

            Say(
                $"The highest that holds {AutomaticLevel.AtLeast:0} pictures a second here: {PictureCost.Best(all, AutomaticLevel.AtLeast)}"
            );
        }

        // What keeps the processor busy, by the engine's own names for it: with nothing drawn, the forty longest and all that throws memory away.
        IEnumerator TheGameItself()
        {
            Camera eye = Camera.main;
            int saw = eye.cullingMask;
            eye.cullingMask = 0;
            yield return Measure();
            Say($"The game itself: {_last.Frame:0.00} ms, garbage {_wasted:0.0} KB a picture");
            var handles = new List<Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle>();
            Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetAvailable(handles);
            var all = handles
                .Select(Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetDescription)
                .Where(d => d.UnitType == ProfilerMarkerDataUnit.TimeNanoseconds)
                .Select(d =>
                    (
                        d.Name,
                        Recorder: new ProfilerRecorder(
                            d.Category,
                            d.Name,
                            40,
                            ProfilerRecorderOptions.Default | ProfilerRecorderOptions.SumAllSamplesInFrame
                        )
                    )
                )
                .ToList();
            foreach (var one in all)
            {
                one.Recorder.Start();
            }

            yield return new WaitForSecondsRealtime(6f);
            foreach (
                var one in all.Select(o => (o.Name, Ms: PictureCost.Middle(o.Recorder.ToArray().Select(v => v.Value / 1e6f))))
                    .OrderByDescending(o => o.Ms)
                    .Take(60)
            )
            {
                Say($"    {one.Name}: {one.Ms:0.00} ms");
            }

            foreach (var one in all)
            {
                one.Recorder.Dispose();
            }

            eye.cullingMask = saw;
        }

        // The middle of all pictures of a second and a half: what the processor and the graphics chip each took, in milliseconds.
        IEnumerator Measure()
        {
            Application.targetFrameRate = -1; // as fast as it can: a level's own limit would hide what the picture costs
            yield return new WaitForSecondsRealtime(Settles);
            var chip = new List<float>();
            var game = new List<float>();
            var hands = new List<float>();
            var garbage = new List<float>();
            var frame = new List<float>();
            for (float t = 0f; t < Looks; t += Time.unscaledDeltaTime)
            {
                yield return null;
                FrameTimingManager.CaptureFrameTimings();
                garbage.Add(_garbage.LastValue / 1024f);
                if (FrameTimingManager.GetLatestTimings(1, _timing) > 0)
                {
                    chip.Add((float)_timing[0].gpuFrameTime);
                    game.Add((float)_timing[0].cpuMainThreadFrameTime);
                    hands.Add((float)_timing[0].cpuRenderThreadFrameTime);
                }

                frame.Add(Time.unscaledDeltaTime * 1000f);
            }

            _wasted = PictureCost.Middle(garbage);
            _last = new PictureCost(
                _triangles.LastValue,
                _draws.LastValue,
                PictureCost.Middle(frame),
                PictureCost.Middle(chip),
                PictureCost.Middle(game),
                PictureCost.Middle(hands)
            );
        }

        static void Keep(string name)
        {
            RenderTexture seen = Camera.main.targetTexture;
            var picture = new Texture2D(seen.width, seen.height, TextureFormat.RGB24, false);
            RenderTexture.active = seen;
            picture.ReadPixels(new Rect(0f, 0f, seen.width, seen.height), 0, 0);
            RenderTexture.active = null;
            System.IO.Directory.CreateDirectory("Builds/Previews");
            System.IO.File.WriteAllBytes($"Builds/Previews/{name}.png", picture.EncodeToPNG());
        }

        void Say(string line)
        {
            _table.AppendLine(line);
            _news = $"Measuring: please do not touch the screen ({++_lines})";
            Debug.Log("IDUKKI_COST " + line);
        }
    }
}
