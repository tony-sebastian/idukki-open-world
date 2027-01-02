using System;
using System.Collections.Generic;
using System.Globalization;

namespace OpenWorld.Rules.Diagnostics
{
    /// <summary>
    /// What the view from above sees second by second, as a line for the recording: in which shapes the trees are drawn, how many changed their shape before
    /// his eyes and how many of them at the very same time, and how much is drawn where he does not look.
    /// </summary>
    public sealed class TopWatch
    {
        /// <summary>So many trees changing together are seen as a jump.</summary>
        public const int Jump = 25;

        int _changed;
        int _together;
        int _came;
        float _turned;
        float _looked = float.NaN;

        /// <summary>One look from above.</summary>
        /// <param name="heading">Which way he looks, in degrees.</param>
        /// <param name="changed">Trees in his view that have another shape than at the last look.</param>
        /// <param name="came">Trees that changed from the forest's card to a tree of their own, or back, since the last look.</param>
        public void Look(float heading, int changed, int came)
        {
            if (!float.IsNaN(_looked))
            {
                _turned += Math.Abs(Maths.DeltaAngle(_looked, heading));
            }

            _looked = heading;
            _changed += changed;
            _came += came;
            _together = Math.Max(_together, Math.Max(changed, came));
        }

        /// <summary>The second is over: its line, and a new one begins.</summary>
        /// <param name="trees">How many trees are whole, simpler, flat, and only kept ready.</param>
        /// <param name="outside">Share of what lies outside his view that is drawn all the same, the ground left out.</param>
        public string Say(IReadOnlyList<int> trees, float across, float outside)
        {
            string line = string.Format(
                CultureInfo.InvariantCulture,
                "looks {0:0} degrees, turned {1:0}; trees whole {2}, simpler {3}, flat {4}, ready {5}; changed shape {6}, "
                    + "card to tree {7}, most at once {8}{9}; of {10:0} m: drawn outside his view {11:0} %",
                _looked,
                _turned,
                trees[0],
                trees[1],
                trees[2],
                trees[3],
                _changed,
                _came,
                _together,
                _together >= Jump ? " JUMP" : "",
                across,
                outside * 100f
            );
            _changed = _together = _came = 0;
            _turned = 0f;
            return line;
        }
    }
}
