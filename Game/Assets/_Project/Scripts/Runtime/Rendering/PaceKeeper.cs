using Idukki.Core;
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
        bool _hurries;
        bool _waits;

        /// <summary>Off while a measurement asks what a level really costs.</summary>
        public bool Works { get; set; } = true;

        /// <summary>The share of the level's own lines to draw.</summary>
        public float Sharpness => Auto?.Sharpness ?? _steady.Sharpness;

        /// <summary>The level finds itself, or null.</summary>
        public AutomaticLevel Auto { get; private set; }

        /// <summary>Behind the game's name: it waits until everything has been drawn once, and then looks for shorter times.</summary>
        public void AtTheStart(bool measures)
        {
            _hurries = measures;
            _waits = !measures;
        }

        public void StartIsOver() => _hurries = _waits = false;

        /// <summary>Another level: all lines again.</summary>
        public void StartAnew(AutomaticLevel auto)
        {
            Auto = auto;
            _steady = new SteadyPicture();
        }

        /// <summary>The start: everything is being drawn for the first time, and nobody sees it.</summary>
        public bool Waits => _waits;

        /// <summary>No level has to be found, or Auto has found one that runs well.</summary>
        public bool Found => Auto == null || Auto.Content;

        /// <summary>What is drawn now is what he plays with.</summary>
        public bool MayLook => !GameState.MenuOpen && !_waits;

        /// <summary>A picture has been drawn. True when Auto has found another step with it.</summary>
        public bool Steps(bool counts)
        {
            if (Auto == null)
            {
                return false;
            }

            Auto.Hurries = _hurries; // nobody sees it change
            return Auto.Drawn(Time.unscaledDeltaTime, counts);
        }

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
