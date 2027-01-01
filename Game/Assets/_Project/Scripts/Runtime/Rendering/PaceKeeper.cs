using Idukki.Diagnostics;
using Idukki.Rules.Picture;
using UnityEngine;

namespace Idukki.Rendering
{
    /// <summary>
    /// How sharp the level is drawn, so that it keeps its pace. Auto has steps of its own; for a level the player chose himself the chip is asked what each
    /// picture took, and the rule is told (<see cref="SteadyPicture"/>).
    /// </summary>
    sealed class PaceKeeper
    {
        readonly ChipTime _chip = new ChipTime();
        SteadyPicture _steady = new SteadyPicture();

        /// <summary>Off while a measurement asks what a level really costs.</summary>
        public bool Works { get; set; } = true;

        /// <summary>The share of the level's own lines to draw.</summary>
        public float Sharpness => Auto?.Sharpness ?? _steady.Sharpness;

        /// <summary>The level finds itself, or null.</summary>
        public AutomaticLevel Auto { get; private set; }

        /// <summary>Another level: all lines again.</summary>
        public void StartAnew(AutomaticLevel auto)
        {
            Auto = auto;
            _steady = new SteadyPicture();
        }

        /// <summary>A picture has been drawn. True when Auto has found another step with it.</summary>
        public bool Steps(bool counts) => Auto != null && Auto.Drawn(Time.unscaledDeltaTime, counts);

        /// <summary>A picture has been drawn. True when the sharpness has changed with it.</summary>
        public bool Drawn(bool counts)
        {
            if (Auto != null || !Works || !_steady.Drawn(Time.unscaledDeltaTime, _chip.Last(), counts))
            {
                return false;
            }

            GameLog.Say("graphics", $"drawn {Sharpness * 100f:0} % sharp, to keep the pace");
            return true;
        }
    }
}
