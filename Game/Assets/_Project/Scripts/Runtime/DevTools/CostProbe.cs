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
using UnityEngine.Rendering.Universal;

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
            foreach ((string what, Action<bool> there) in Parts().ToList())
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
            Say(
                $"{System.DateTime.Now:yyyy-MM-dd HH:mm}, version {Application.version}, {SystemInfo.operatingSystem}, "
                    + $"{SystemInfo.systemMemorySize} MB, {SystemInfo.graphicsMemorySize} MB for pictures"
            );
            Say($"{SystemInfo.processorType}, {SystemInfo.processorCount} cores");
            Say(
                $"{SystemInfo.deviceModel}, {SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsDeviceType}, {Screen.width}x{Screen.height}"
            );
            Say(SystemInfo.graphicsDeviceVersion);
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
            _news =
                "Saved: "
                + SavedFile.Keep($"measure {System.DateTime.Now:yyyy-MM-dd HH.mm.ss}.txt", _table.ToString())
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
                Say($"    {QualityLevels.NameOf(level)}: {_last.Against(AutomaticLevel.AtLeast)}");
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

        static IEnumerable<(string, Action<bool>)> Parts()
        {
            Camera eye = Camera.main;
            UniversalAdditionalCameraData how = eye.GetUniversalAdditionalCameraData();
            Terrain[] grounds = Ground.There().ToArray();
            FarForest[] forests = FindObjectsByType<FarForest>();
            QualityLevels levels = QualityLevels.Instance;
            yield return ("shadows", there => how.renderShadows = there);
            yield return ("colours, bloom", there => how.renderPostProcessing = there);
            yield return ("grass", there => Without(levels, there, grounds, t => t.detailObjectDistance = 0f));
            yield return ("trees and shrubs", there =>
            {
                Without(levels, there, grounds, t => t.treeDistance = 0f);
                Each(forests, f => f.enabled = there);
            });
            yield return ("ground", there => Each(grounds, t => t.drawHeightmap = there));
            yield return ("water mirror", there => eye.GetComponent<WaterMirror>().enabled = there);
            foreach (IGrouping<string, Renderer> kind in FindObjectsByType<Renderer>().Where(r => r.enabled && r.isVisible).GroupBy(Kind))
            {
                Renderer[] these = kind.ToArray();
                yield return ($"{kind.Key} ({these.Length})", there => Each(these, r => r.enabled = there));
            }
        }

        static void Each<T>(IEnumerable<T> all, Action<T> does)
            where T : UnityEngine.Object
        {
            foreach (T one in all.Where(o => o))
            {
                does(one);
            }
        }

        // The levels put back what they want on the ground as soon as they are at work again.
        static void Without(QualityLevels levels, bool there, Terrain[] grounds, Action<Terrain> leavesOut)
        {
            levels.enabled = there;
            if (!there)
            {
                Each(grounds, leavesOut);
            }
        }

        // What it belongs to: the name under the square of the world, or at the very top.
        static string Kind(Renderer r)
        {
            Transform t = r.transform;
            while (t.parent && t.parent.parent && !t.parent.name.StartsWith("Square", StringComparison.Ordinal))
            {
                t = t.parent;
            }

            string name = t.parent && t.parent.name.StartsWith("Square", StringComparison.Ordinal) ? t.name : t.root.name;
            return name.Split('(')[0].TrimEnd(' ', '0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
        }
    }
}
