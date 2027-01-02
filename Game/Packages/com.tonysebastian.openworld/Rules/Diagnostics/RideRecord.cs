using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace OpenWorld.Rules.Diagnostics
{
    /// <summary>
    /// A recorded ride, and what it says: how it ran as a whole, its worst moments with what happened just before, where and at what it ran slowly, what each
    /// part of the picture costs, and every second with every event in between. It reads no clock and knows no engine.
    /// </summary>
    public sealed class RideRecord
    {
        const int WorstShown = 12;
        const float JustBefore = 3f; // seconds: what happened then may have caused it
        const float Apart = 3f; // two bad seconds closer than this are one moment

        readonly List<RideSecond> _seconds = new List<RideSecond>();
        readonly List<(float At, string What)> _events = new List<(float At, string What)>();
        readonly float _pace;

        /// <param name="pace">The pictures a second that are wanted.</param>
        public RideRecord(float pace) => _pace = pace;

        public int Seconds => _seconds.Count;

        IEnumerable<RideSecond> AsItIs => _seconds.Where(s => s.AsItIs);

        /// <summary>Which of the log's areas belong in a recording: not the pulse, which it measures better itself, nor the lists of labels.</summary>
        public static bool Keeps(string area) => area != "pulse" && area != "ui";

        public void Add(RideSecond second) => _seconds.Add(second);

        public void Note(float at, string what) => _events.Add((at, what));

        /// <summary>The whole report.</summary>
        public IEnumerable<string> Lines() =>
            Whole()
                .Concat(Worst())
                .Concat(Groups("By place (slowest first):", s => s.Scene.Place))
                .Concat(Groups("By what he did (slowest first):", s => s.Scene.Doing))
                .Concat(Groups("By level:", s => s.Scene.Level))
                .Concat(Parts())
                .Concat(Everything(0));

        /// <summary>Every second from this one on, with the events in between: also what is kept as a draft while he still rides.</summary>
        public IEnumerable<string> Everything(int from)
        {
            if (from == 0)
            {
                yield return "";
                yield return "Every second (time, pictures a second, longest picture, cost, garbage, what he did, where, level, sky; > is an event):";
            }

            foreach (
                (float _, string line) in _seconds
                    .Skip(from)
                    .Select(s => (s.At, Row(s)))
                    .Concat(_events.Where(e => e.At >= from).Select(e => (e.At, $"  {Clock(e.At)} > {e.What}")))
                    .OrderBy(l => l.At)
            )
            {
                yield return line;
            }
        }

        /// <summary>Minutes and seconds.</summary>
        public static string Clock(float seconds) => $"{(int)seconds / 60}:{(int)seconds % 60:00}";

        static string Row(RideSecond s)
        {
            RideScene at = s.Scene;
            string tried = "";
            if (!s.AsItIs)
            {
                tried = s.Without.Length == 0 ? " [put back]" : $" [without {s.Without}]";
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                "  {0} {1} fps, longest {2:0} ms, {3}, {4:0.0} KB, {5} {6:0} km/h, {7} ({8}, {9}), {10}, {11}{12}{13}",
                Clock(s.At),
                s.Frames,
                s.Worst,
                s.Cost,
                s.Garbage,
                at.Doing,
                at.Speed,
                at.Place,
                at.X,
                at.Z,
                at.Level,
                at.Sky,
                at.Loading ? ", ground still coming" : "",
                tried
            );
        }

        IEnumerable<string> Whole()
        {
            List<RideSecond> all = AsItIs.ToList();
            yield return "";
            yield return $"Recorded: {Clock(_seconds.Count)} of play, {_events.Count} events";
            if (all.Count == 0)
            {
                yield break;
            }

            yield return Number(
                "The whole ride: {0:0.0} pictures a second, in the middle {1}",
                all.Average(s => (float)s.Frames),
                Middle(all)
            );
            yield return $"Seconds under {_pace:0} pictures: {all.Count(s => s.Frames < _pace * 0.97f)} of {all.Count}";
            yield return $"Seconds with a picture over {FrameTally.SlowFrame * 1000f:0} ms (felt as a hitch): "
                + all.Count(s => s.Worst > FrameTally.SlowFrame * 1000f);
        }

        IEnumerable<string> Worst()
        {
            yield return "";
            yield return "The worst moments, and what happened just before:";
            var shown = new List<float>();
            foreach (RideSecond s in AsItIs.OrderByDescending(s => s.Worst))
            {
                if (shown.Count >= WorstShown)
                {
                    yield break;
                }

                if (shown.Any(at => Math.Abs(at - s.At) < Apart))
                {
                    continue;
                }

                shown.Add(s.At);
                yield return Row(s);
                foreach ((float at, string what) in _events.Where(e => e.At <= s.At && e.At > s.At - JustBefore))
                {
                    yield return $"      {Clock(at)} > {what}";
                }
            }
        }

        IEnumerable<string> Groups(string head, Func<RideSecond, string> by)
        {
            yield return "";
            yield return head;
            foreach (IGrouping<string, RideSecond> group in AsItIs.GroupBy(by).OrderBy(g => g.Average(s => s.Frames)))
            {
                yield return Number(
                    "    {0}: {1:0.0} fps over {2} s, longest picture {3:0} ms, in the middle {4}",
                    group.Key,
                    group.Average(s => s.Frames),
                    group.Count(),
                    group.Max(s => s.Worst),
                    Middle(group.ToList())
                );
            }
        }

        // Each second without a part is held against the second just before it, and the middle of all those differences is what the part costs.
        IEnumerable<string> Parts()
        {
            var costs = new List<(string What, PictureCost Cost)>();
            for (int i = 1; i < _seconds.Count; i++)
            {
                if (!string.IsNullOrEmpty(_seconds[i].Without) && _seconds[i - 1].AsItIs)
                {
                    costs.Add((_seconds[i].Without, _seconds[i - 1].Cost.Less(_seconds[i].Cost)));
                }
            }

            if (costs.Count == 0)
            {
                yield break;
            }

            yield return "";
            yield return "What each part costs (the second before, less the second without it):";
            foreach (IGrouping<string, (string What, PictureCost Cost)> part in costs.GroupBy(c => c.What))
            {
                yield return $"    {part.Key}: {PictureCost.Middle(part.Select(p => p.Cost).ToList())} (tried {part.Count()} times)";
            }
        }

        static PictureCost Middle(List<RideSecond> these) => PictureCost.Middle(these.Select(s => s.Cost).ToList());

        static string Number(string form, params object[] all) => string.Format(CultureInfo.InvariantCulture, form, all);
    }
}
