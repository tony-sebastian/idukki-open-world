using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Idukki.Controls
{
    /// <summary>
    /// Every input the game reads, defined once. Keyboard keys can be changed by the player (two keys per action) and are saved;
    /// gamepad buttons are fixed for now. Gameplay code reads the actions; only the settings menu calls the rebinding methods.
    /// </summary>
    public sealed class GameControls
    {
        /// <summary>One line of the Controls page: an action the player can give a first and a second key.</summary>
        public sealed class Entry
        {
            public string Label; public InputAction Action; public int Primary, Alternate;
            public int Slot(bool alternate) => alternate ? Alternate : Primary;
        }

        const string PrefKey = "Idukki.Bindings";
        static GameControls _instance;
        /// <summary>The controls the running game uses, with the player's saved keys.</summary>
        public static GameControls Instance => _instance ??= new GameControls(true);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { _instance?.Asset.Disable(); _instance = null; }

        public readonly InputActionAsset Asset;
        public readonly InputActionMap Driving, General;
        public readonly InputAction Throttle, Steer, Handbrake, Horn, ChangeView, Recover, MouseLook, StickLook, Pause;
        public IReadOnlyList<Entry> Rebindable => _entries;

        readonly List<Entry> _entries = new List<Entry>(); readonly bool _persist;

        /// <param name="persist">Load and save the player's keys. Tests pass false so they never touch saved settings.</param>
        public GameControls(bool persist)
        {
            _persist = persist; Asset = ScriptableObject.CreateInstance<InputActionAsset>(); Asset.hideFlags = HideFlags.HideAndDontSave;
            Driving = Asset.AddActionMap("Driving"); General = Asset.AddActionMap("General");

            Throttle = Axis(Driving, "Throttle", "s", "w", "downArrow", "upArrow"); Throttle.AddCompositeBinding("1DAxis").With("Negative", "<Gamepad>/leftTrigger").With("Positive", "<Gamepad>/rightTrigger");
            Steer = Axis(Driving, "Steer", "a", "d", "leftArrow", "rightArrow"); Steer.AddBinding("<Gamepad>/leftStick/x");
            Handbrake = Button(Driving, "Handbrake", "space", "<Gamepad>/buttonSouth");
            Horn = Button(Driving, "Horn", "h", "<Gamepad>/leftStickPress");
            ChangeView = Button(Driving, "ChangeView", "v", "<Gamepad>/rightStickPress");
            Recover = Button(Driving, "Recover", "r", "<Gamepad>/buttonNorth");
            MouseLook = Driving.AddAction("MouseLook", InputActionType.Value, "<Mouse>/delta");
            StickLook = Driving.AddAction("StickLook", InputActionType.Value, "<Gamepad>/rightStick");
            Pause = General.AddAction("Pause", InputActionType.Button, "<Keyboard>/escape"); Pause.AddBinding("<Gamepad>/start");

            Add("Accelerate", Throttle, 2, 5); Add("Brake and reverse", Throttle, 1, 4); Add("Steer left", Steer, 1, 4); Add("Steer right", Steer, 2, 5);
            Add("Handbrake", Handbrake, 0, 1); Add("Horn", Horn, 0, 1); Add("Change view", ChangeView, 0, 1); Add("Put the vehicle back on its wheels", Recover, 0, 1);

            if (_persist) Deserialize(PlayerPrefs.GetString(PrefKey, ""));
            Asset.Enable();
        }

        // Bindings 0-2: composite and its two keys; 3-5: the second pair. Negative is always added first.
        static InputAction Axis(InputActionMap map, string name, string negative, string positive, string negative2, string positive2)
        {
            InputAction a = map.AddAction(name, InputActionType.Value);
            a.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/" + negative).With("Positive", "<Keyboard>/" + positive);
            a.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/" + negative2).With("Positive", "<Keyboard>/" + positive2);
            return a;
        }

        // Binding 0: the key; 1: an empty second key the player may fill; 2: the gamepad button.
        static InputAction Button(InputActionMap map, string name, string key, string gamepad)
        {
            InputAction a = map.AddAction(name, InputActionType.Button); a.AddBinding("<Keyboard>/" + key); a.AddBinding(""); a.AddBinding(gamepad); return a;
        }

        void Add(string label, InputAction action, int primary, int alternate) => _entries.Add(new Entry { Label = label, Action = action, Primary = primary, Alternate = alternate });

        /// <summary>The control path a slot uses now, such as "&lt;Keyboard&gt;/w"; empty when the slot has no key.</summary>
        public static string Path(Entry entry, bool alternate) => entry.Action.bindings[entry.Slot(alternate)].effectivePath ?? "";

        /// <summary>The key's name for the screen, such as "W" or "Up Arrow"; "Not set" for an empty slot.</summary>
        public static string KeyName(Entry entry, bool alternate)
        {
            string path = Path(entry, alternate);
            return path.Length == 0 ? "Not set" : InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
        }

        /// <summary>Gives a slot a key. If another action already used that key, the two swap, so no key ever does two things.</summary>
        public void SetKey(Entry entry, bool alternate, string path)
        {
            string previous = Path(entry, alternate); entry.Action.ApplyBindingOverride(entry.Slot(alternate), path ?? "");
            ResolveClash(entry, alternate, previous); Save();
        }

        /// <summary>
        /// Waits for the player to press a key and gives it to the slot (Escape cancels). The Driving map must be disabled while this
        /// runs, which it is whenever a menu is open. <paramref name="finished"/> is called either way.
        /// </summary>
        public InputActionRebindingExtensions.RebindingOperation ListenForKey(Entry entry, bool alternate, Action finished)
        {
            string previous = Path(entry, alternate);
            return entry.Action.PerformInteractiveRebinding(entry.Slot(alternate))
                .WithControlsHavingToMatchPath("<Keyboard>").WithControlsExcluding("<Keyboard>/anyKey").WithCancelingThrough("<Keyboard>/escape")
                .OnMatchWaitForAnother(0.1f)
                .OnComplete(op => { op.Dispose(); ResolveClash(entry, alternate, previous); Save(); finished?.Invoke(); })
                .OnCancel(op => { op.Dispose(); finished?.Invoke(); })
                .Start();
        }

        void ResolveClash(Entry changed, bool changedAlternate, string previous)
        {
            string now = Path(changed, changedAlternate); if (now.Length == 0) return;
            foreach (Entry e in _entries)
                for (int s = 0; s < 2; s++)
                {
                    bool alt = s == 1; if (e == changed && alt == changedAlternate) continue;
                    if (string.Equals(Path(e, alt), now, StringComparison.OrdinalIgnoreCase)) e.Action.ApplyBindingOverride(e.Slot(alt), previous);
                }
        }

        /// <summary>Back to the keys the game ships with.</summary>
        public void ResetToDefaults() { Asset.RemoveAllBindingOverrides(); Save(); }

        void Save() { if (_persist) { PlayerPrefs.SetString(PrefKey, Serialize()); PlayerPrefs.Save(); } }

        /// <summary>
        /// The player's changed keys as text, one "action|binding|path" per line. Not the Input System's own JSON: that identifies
        /// bindings by ids which are new every time the actions are built in code, so it would not survive a restart.
        /// </summary>
        public string Serialize()
        {
            var text = new System.Text.StringBuilder();
            foreach (Entry e in _entries)
                for (int s = 0; s < 2; s++)
                {
                    InputBinding b = e.Action.bindings[e.Slot(s == 1)];
                    if (b.overridePath != null) text.Append(e.Action.name).Append('|').Append(e.Slot(s == 1)).Append('|').Append(b.overridePath).Append('\n');
                }
            return text.ToString();
        }

        /// <summary>Replaces every changed key with the ones in <paramref name="saved"/> (from <see cref="Serialize"/>). Lines it cannot read are skipped.</summary>
        public void Deserialize(string saved)
        {
            Asset.RemoveAllBindingOverrides();
            foreach (string line in (saved ?? "").Split('\n'))
            {
                string[] part = line.Split('|'); if (part.Length != 3 || !int.TryParse(part[1], out int index)) continue;
                InputAction action = Driving.FindAction(part[0]); if (action == null || index < 0 || index >= action.bindings.Count) continue;
                action.ApplyBindingOverride(index, part[2]);
            }
        }
    }
}
