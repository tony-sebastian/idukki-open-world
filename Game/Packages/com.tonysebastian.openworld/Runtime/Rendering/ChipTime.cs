using UnityEngine;

namespace OpenWorld.Rendering
{
    /// <summary>What the graphics chip took for the last picture that is known, by the engine's own clock.</summary>
    sealed class ChipTime
    {
        readonly FrameTiming[] _timing = new FrameTiming[1];

        /// <summary>In milliseconds; 0 where the chip does not tell. Asked once for every picture.</summary>
        public float Last()
        {
            FrameTimingManager.CaptureFrameTimings();
            return FrameTimingManager.GetLatestTimings(1, _timing) > 0 ? (float)_timing[0].gpuFrameTime : 0f;
        }
    }
}
