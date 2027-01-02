using System;
using System.Collections.Generic;
using System.Linq;
using OpenWorld.Rules.Diagnostics;
using Unity.Profiling;
using UnityEngine;

namespace Idukki.DevTools
{
    /// <summary>
    /// Reads what the pictures cost while the game runs, by the engine's own counters (they work in a finished game too, at next to no cost). Told of every
    /// picture, it gives the middle of them when asked.
    /// </summary>
    sealed class PictureMeter : IDisposable
    {
        readonly FrameTiming[] _timing = new FrameTiming[1];
        readonly List<float> _chip = new List<float>();
        readonly List<float> _game = new List<float>();
        readonly List<float> _hands = new List<float>();
        readonly List<float> _garbage = new List<float>();
        readonly List<float> _shapes = new List<float>();
        readonly List<float> _calls = new List<float>();
        readonly List<float> _frame = new List<float>();
        ProfilerRecorder _triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
        ProfilerRecorder _draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
        ProfilerRecorder _thrown = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");

        /// <summary>Pictures since it was last cleared.</summary>
        public int Frames => _frame.Count;

        /// <summary>The longest of them, in milliseconds.</summary>
        public float Worst => _frame.DefaultIfEmpty(0f).Max();

        /// <summary>Memory thrown away for a picture, in KB.</summary>
        public float Garbage => PictureCost.Middle(_garbage);

        /// <summary>The middle of all of them.</summary>
        public PictureCost Cost =>
            new PictureCost(
                (long)PictureCost.Middle(_shapes),
                (long)PictureCost.Middle(_calls),
                PictureCost.Middle(_frame),
                PictureCost.Middle(_chip),
                PictureCost.Middle(_game),
                PictureCost.Middle(_hands)
            );

        /// <summary>A picture has been drawn.</summary>
        public void Picture()
        {
            FrameTimingManager.CaptureFrameTimings();
            _shapes.Add(_triangles.LastValue);
            _calls.Add(_draws.LastValue);
            _garbage.Add(_thrown.LastValue / 1024f);
            if (FrameTimingManager.GetLatestTimings(1, _timing) > 0)
            {
                _chip.Add((float)_timing[0].gpuFrameTime);
                _game.Add((float)_timing[0].cpuMainThreadFrameTime);
                _hands.Add((float)_timing[0].cpuRenderThreadFrameTime);
            }

            _frame.Add(Time.unscaledDeltaTime * 1000f);
        }

        public void Clear()
        {
            _chip.Clear();
            _game.Clear();
            _hands.Clear();
            _garbage.Clear();
            _shapes.Clear();
            _calls.Clear();
            _frame.Clear();
        }

        public void Dispose()
        {
            _triangles.Dispose();
            _draws.Dispose();
            _thrown.Dispose();
        }
    }
}
