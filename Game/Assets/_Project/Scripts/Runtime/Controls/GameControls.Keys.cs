using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Idukki.Controls
{
    public sealed partial class GameControls
    {
        /// <summary>The control path a slot uses now, such as "&lt;Keyboard&gt;/w"; empty when the slot has no key.</summary>
        public static string Path(Entry entry, bool alternate) => entry.Action.bindings[entry.Slot(alternate)].effectivePath ?? "";

        /// <summary>The key's name for the screen, such as "W" or "Up Arrow"; "Not set" for an empty slot.</summary>
        public static string KeyName(Entry entry, bool alternate)
        {
            string path = Path(entry, alternate);
            return NameOf(path);
        }

        /// <summary>The gamepad button's name; empty for actions a stick or a trigger does.</summary>
        public static string PadName(Entry entry) => entry.Pad < 0 ? "" : NameOf(entry.Action.bindings[entry.Pad].effectivePath ?? "");

        public static string PadPath(Entry entry) => entry.Pad < 0 ? "" : entry.Action.bindings[entry.Pad].effectivePath ?? "";

        static string NameOf(string path)
        {
            int slash = path.IndexOf('/');
            if (
                path.StartsWith("<Gamepad>", StringComparison.Ordinal)
                && slash > 0
                && PadNames.TryGetValue(path.Substring(slash + 1), out string pad)
            )
            {
                return pad;
            }

            return path.Length == 0
                ? "Not set"
                : InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
        }

        /// <summary>
        /// Gives a slot a key. If another action that is live at the same time already used that key, the two swap, so no key ever does
        /// two things at once. A driving key and an on-foot key may be the same key.
        /// </summary>
        public void SetKey(Entry entry, bool alternate, string path)
        {
            string previous = Path(entry, alternate);
            entry.Action.ApplyBindingOverride(entry.Slot(alternate), path ?? "");
            ResolveClash(entry, alternate, previous);
            Save();
        }

        /// <summary>
        /// Waits for the player to press a key and gives it to the slot (Escape cancels). The Driving map must be disabled while this
        /// runs, which they are whenever a menu is open (<see cref="Paused"/>). <paramref name="finished"/> is called either way.
        /// </summary>
        public InputActionRebindingExtensions.RebindingOperation ListenForKey(Entry entry, bool alternate, Action finished)
        {
            string previous = Path(entry, alternate);
            return entry
                .Action.PerformInteractiveRebinding(entry.Slot(alternate))
                .WithControlsHavingToMatchPath("<Keyboard>")
                .WithControlsExcluding("<Keyboard>/anyKey")
                .WithCancelingThrough("<Keyboard>/escape")
                .OnMatchWaitForAnother(0.1f)
                .OnComplete(op =>
                {
                    op.Dispose();
                    ResolveClash(entry, alternate, previous);
                    Save();
                    finished?.Invoke();
                })
                .OnCancel(op =>
                {
                    op.Dispose();
                    finished?.Invoke();
                })
                .Start();
        }

        /// <summary>Gives an action another gamepad button; one that had it before takes the old one.</summary>
        public void SetPad(Entry entry, string path)
        {
            if (entry.Pad < 0)
            {
                return;
            }

            string previous = PadPath(entry);
            entry.Action.ApplyBindingOverride(entry.Pad, path ?? "");
            ResolvePad(entry, previous);
            Save();
        }

        /// <summary>Waits for a gamepad button and gives it to the action (Escape on the keyboard cancels). Sticks and triggers steer, walk, look and drive, so
        /// they are not offered.</summary>
        public InputActionRebindingExtensions.RebindingOperation ListenForPad(Entry entry, Action finished)
        {
            string previous = PadPath(entry);
            var op = entry
                .Action.PerformInteractiveRebinding(entry.Pad)
                .WithControlsHavingToMatchPath("<Gamepad>")
                .WithCancelingThrough("<Keyboard>/escape")
                .WithExpectedControlType("Button")
                .OnMatchWaitForAnother(0.1f);
            foreach (
                string taken in new[]
                {
                    "leftTrigger",
                    "rightTrigger",
                    "leftStick",
                    "rightStick",
                    "leftStick/up",
                    "leftStick/down",
                    "leftStick/left",
                    "leftStick/right",
                    "rightStick/up",
                    "rightStick/down",
                    "rightStick/left",
                    "rightStick/right",
                    "start",
                }
            )
            {
                op.WithControlsExcluding("<Gamepad>/" + taken);
            }

            return op.OnComplete(o =>
                {
                    o.Dispose();
                    string now = PadPath(entry);
                    int slash = now.IndexOf('/', 1);
                    if (slash > 0 && !now.StartsWith('<'))
                    {
                        entry.Action.ApplyBindingOverride(entry.Pad, "<Gamepad>" + now.Substring(slash));
                    }

                    ResolvePad(entry, previous);
                    Save();
                    finished?.Invoke();
                })
                .OnCancel(o =>
                {
                    o.Dispose();
                    finished?.Invoke();
                })
                .Start();
        }

        void ResolvePad(Entry changed, string previous)
        {
            string now = PadPath(changed);
            if (now.Length == 0)
            {
                return;
            }

            foreach (Entry e in _entries)
            {
                if (
                    e == changed
                    || e.Pad < 0
                    || (e.Context != changed.Context && e.Context != ControlContext.Always && changed.Context != ControlContext.Always)
                )
                {
                    continue;
                }

                if (string.Equals(PadPath(e), now, StringComparison.OrdinalIgnoreCase))
                {
                    e.Action.ApplyBindingOverride(e.Pad, previous);
                }
            }
        }

        void ResolveClash(Entry changed, bool changedAlternate, string previous)
        {
            string now = Path(changed, changedAlternate);
            if (now.Length == 0)
            {
                return;
            }

            foreach (Entry e in _entries)
            {
                for (int s = 0; s < 2; s++)
                {
                    bool alt = s == 1;
                    if (e == changed && alt == changedAlternate)
                    {
                        continue;
                    }

                    if (e.Context != changed.Context && e.Context != ControlContext.Always && changed.Context != ControlContext.Always)
                    {
                        continue; // never live together
                    }

                    if (string.Equals(Path(e, alt), now, StringComparison.OrdinalIgnoreCase))
                    {
                        e.Action.ApplyBindingOverride(e.Slot(alt), previous);
                    }
                }
            }
        }
    }
}
