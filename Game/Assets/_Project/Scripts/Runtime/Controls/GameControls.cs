using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Idukki.Controls
{
    /// <summary>When a control applies: only at the wheel, only on foot, or always.</summary>
    public enum ControlContext
    {
        Driving,
        OnFoot,
        Always,
    }

    /// <summary>
    /// Every input the game reads, defined once. Keyboard keys (two per action) and gamepad buttons can be changed by the player and are saved;
    /// only the sticks and the triggers are fixed. Gameplay code reads the actions; only the settings menu calls the rebinding methods.
    /// </summary>
    public sealed class GameControls
    {
        /// <summary>One line of the Controls page: an action the player can give a first and a second key.</summary>
        public sealed class Entry
        {
            public string Label { get; set; }
            public ControlContext Context { get; set; }
            public InputAction Action { get; set; }
            public int Primary { get; set; }
            public int Alternate { get; set; }

            /// <summary>The binding that holds the gamepad button; -1 where a stick or a trigger does it.</summary>
            public int Pad => Action.type == InputActionType.Button && Action.bindings.Count > 2 ? 2 : -1;

            public int Slot(bool alternate) => alternate ? Alternate : Primary;
        }

        const string PrefKey = "Idukki.Bindings";

        [NoAutoStaticsCleanup]
        static GameControls _instance;

        /// <summary>The controls the running game uses, with the player's saved keys.</summary>
        public static GameControls Instance => _instance ??= new GameControls(true);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            _instance?.Asset.Disable();
            _instance = null;
        }

        public InputActionAsset Asset { get; }
        public InputActionMap Driving { get; }
        public InputActionMap OnFoot { get; }
        public InputActionMap General { get; }
        public InputAction Throttle { get; }
        public InputAction Steer { get; }
        public InputAction Handbrake { get; }
        public InputAction Horn { get; }
        public InputAction ChangeView { get; }
        public InputAction Recover { get; }
        public InputAction Work { get; }
        public InputAction Lamps { get; }
        public InputAction MouseLook { get; }
        public InputAction StickLook { get; }
        public InputAction Pause { get; }
        public InputAction Map { get; }
        public InputAction Weapon { get; }
        public InputAction Strike { get; }
        public InputAction Walk { get; }
        public InputAction Run { get; }
        public InputAction Jump { get; }
        public InputAction Dive { get; }
        public InputAction WalkView { get; }
        public InputAction WalkLook { get; }
        public InputAction WalkStickLook { get; }
        public InputAction EnterExit { get; }
        public InputAction Talk { get; }
        public InputAction Mundu { get; }
        public InputAction Shirt { get; }
        public InputAction MunduOff { get; }
        public IReadOnlyList<Entry> Rebindable => _entries;

        readonly List<Entry> _entries = new List<Entry>();
        readonly bool _persist;
        ControlContext _mode = ControlContext.Driving;
        bool _paused;

        /// <summary>Which set of controls is live: the driving ones or the on-foot ones. The controls marked Always work in both.</summary>
        public ControlContext Mode
        {
            get => _mode;
            set
            {
                _mode = value;
                ApplyMaps();
            }
        }

        /// <summary>While paused (a menu is open) neither set is live; only the menu key is.</summary>
        public bool Paused
        {
            get => _paused;
            set
            {
                _paused = value;
                ApplyMaps();
            }
        }

        void ApplyMaps()
        {
            if (!_paused && _mode == ControlContext.Driving)
            {
                Driving.Enable();
            }
            else
            {
                Driving.Disable();
            }

            if (!_paused && _mode == ControlContext.OnFoot)
            {
                OnFoot.Enable();
            }
            else
            {
                OnFoot.Disable();
            }

            if (_paused)
            {
                EnterExit.Disable();
            }
            else
            {
                EnterExit.Enable();
            }
        }

        /// <param name="persist">Load and save the player's keys. Tests pass false so they never touch saved settings.</param>
        public GameControls(bool persist)
        {
            _persist = persist;
            Asset = ScriptableObject.CreateInstance<InputActionAsset>();
            Asset.hideFlags = HideFlags.HideAndDontSave;
            Driving = Asset.AddActionMap("Driving");
            OnFoot = Asset.AddActionMap("OnFoot");
            General = Asset.AddActionMap("General");

            Throttle = Axis(Driving, "Throttle", "s", "w", "downArrow", "upArrow");
            Throttle.AddCompositeBinding("1DAxis").With("Negative", "<Gamepad>/leftTrigger").With("Positive", "<Gamepad>/rightTrigger");
            Steer = Axis(Driving, "Steer", "a", "d", "leftArrow", "rightArrow");
            Steer.AddBinding("<Gamepad>/leftStick/x");
            Handbrake = Button(Driving, "Handbrake", "space", "<Gamepad>/buttonSouth");
            Horn = Button(Driving, "Horn", "h", "<Gamepad>/leftStickPress");
            ChangeView = Button(Driving, "ChangeView", "v", "<Gamepad>/rightStickPress");
            Recover = Button(Driving, "Recover", "r", "<Gamepad>/select");
            Work = Button(Driving, "Work", "t", "<Gamepad>/dpad/down");
            Lamps = Button(Driving, "Lamps", "l", "<Gamepad>/dpad/left");
            MouseLook = Driving.AddAction("MouseLook", InputActionType.Value, "<Mouse>/delta");
            StickLook = Driving.AddAction("StickLook", InputActionType.Value, "<Gamepad>/rightStick");
            Pause = General.AddAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            Pause.AddBinding("<Gamepad>/start");
            EnterExit = Button(General, "EnterExit", "f", "<Gamepad>/buttonNorth");
            Map = Button(General, "Map", "m", "<Gamepad>/dpad/up");

            // On foot. Bindings 0-4: the composite and its up, down, left, right keys; 5-9: the second set.
            Walk = OnFoot.AddAction("Walk", InputActionType.Value);
            Walk.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            Walk.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            Walk.AddBinding("<Gamepad>/leftStick");
            Run = Button(OnFoot, "Run", "leftShift", "<Gamepad>/leftStickPress");
            Jump = Button(OnFoot, "Jump", "space", "<Gamepad>/buttonSouth");
            Weapon = Button(OnFoot, "Weapon", "q", "<Gamepad>/dpad/right");
            Strike = OnFoot.AddAction("Strike", InputActionType.Button, "<Mouse>/leftButton");
            Strike.AddBinding("<Gamepad>/rightTrigger");
            Dive = Button(OnFoot, "Dive", "leftCtrl", "<Gamepad>/buttonEast");
            WalkView = Button(OnFoot, "ChangeView", "v", "<Gamepad>/rightStickPress");
            Talk = Button(OnFoot, "Talk", "e", "<Gamepad>/buttonWest");
            Mundu = Button(OnFoot, "Mundu", "g", "<Gamepad>/dpad/left");
            Shirt = Button(OnFoot, "Shirt", "h", "<Gamepad>/dpad/down");
            MunduOff = Button(OnFoot, "MunduOff", "j", "");
            WalkLook = OnFoot.AddAction("Look", InputActionType.Value, "<Mouse>/delta");
            WalkStickLook = OnFoot.AddAction("StickLook", InputActionType.Value, "<Gamepad>/rightStick");

            const ControlContext D = ControlContext.Driving;
            const ControlContext F = ControlContext.OnFoot;
            Add("Accelerate", D, Throttle, 2, 5);
            Add("Brake and reverse", D, Throttle, 1, 4);
            Add("Steer left", D, Steer, 1, 4);
            Add("Steer right", D, Steer, 2, 5);
            Add("Handbrake", D, Handbrake, 0, 1);
            Add("Horn", D, Horn, 0, 1);
            Add("Lamps on or off", D, Lamps, 0, 1);
            Add("Change view", D, ChangeView, 0, 1);
            Add("Put the vehicle back on its wheels", D, Recover, 0, 1);
            Add("Take passengers, or stop taking them", D, Work, 0, 1);
            Add("Walk forward", F, Walk, 1, 6);
            Add("Walk back", F, Walk, 2, 7);
            Add("Step left", F, Walk, 3, 8);
            Add("Step right", F, Walk, 4, 9);
            Add("Run", F, Run, 0, 1);
            Add("Jump", F, Jump, 0, 1);
            Add("Roll, slide when running, dive when swimming", F, Dive, 0, 1);
            Add("Draw or put away the urumi (left mouse button: strike, held: whirl; without it, fists)", F, Weapon, 0, 1);
            Add("Change view on foot", F, WalkView, 0, 1);
            Add("Talk to someone", F, Talk, 0, 1);
            Add("Fold the mundu up, or let it down", F, Mundu, 0, 1);
            Add("Take the shirt off, or put it on", F, Shirt, 0, 1);
            Add("Take the mundu off, or put it on", F, MunduOff, 0, 1);
            Add("Get in or out of a vehicle", ControlContext.Always, EnterExit, 0, 1);
            Add("Map", ControlContext.Always, Map, 0, 1);

            if (_persist)
            {
                Deserialize(PlayerPrefs.GetString(PrefKey, ""));
            }

            General.Enable();
            ApplyMaps();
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
            InputAction a = map.AddAction(name, InputActionType.Button);
            a.AddBinding("<Keyboard>/" + key);
            a.AddBinding("");
            a.AddBinding(gamepad);
            return a;
        }

        void Add(string label, ControlContext context, InputAction action, int primary, int alternate) =>
            _entries.Add(
                new Entry
                {
                    Label = label,
                    Context = context,
                    Action = action,
                    Primary = primary,
                    Alternate = alternate,
                }
            );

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

        [NoAutoStaticsCleanup]
        static readonly Dictionary<string, string> PadNames = new Dictionary<string, string>
        {
            { "buttonSouth", "A" },
            { "buttonEast", "B" },
            { "buttonWest", "X" },
            { "buttonNorth", "Y" },
            { "leftShoulder", "LB" },
            { "rightShoulder", "RB" },
            { "leftTrigger", "LT" },
            { "rightTrigger", "RT" },
            { "leftStickPress", "Left stick click" },
            { "rightStickPress", "Right stick click" },
            { "select", "View" },
            { "start", "Menu" },
            { "dpad/up", "D-pad up" },
            { "dpad/down", "D-pad down" },
            { "dpad/left", "D-pad left" },
            { "dpad/right", "D-pad right" },
        };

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

        /// <summary>Back to the keys the game ships with.</summary>
        public void ResetToDefaults()
        {
            Asset.RemoveAllBindingOverrides();
            Save();
        }

        void Save()
        {
            if (_persist)
            {
                PlayerPrefs.SetString(PrefKey, Serialize());
                PlayerPrefs.Save();
                Diagnostics.GameLog.Note("keys", "the player's keys were saved");
            }
        }

        /// <summary>
        /// The player's changed keys as text, one "map/action|binding|path" per line. Not the Input System's own JSON: that identifies
        /// bindings by ids which are new every time the actions are built in code, so it would not survive a restart.
        /// </summary>
        public string Serialize()
        {
            var text = new System.Text.StringBuilder();
            foreach (Entry e in _entries)
            {
                for (int s = 0; s < 2; s++)
                {
                    InputBinding b = e.Action.bindings[e.Slot(s == 1)];
                    if (b.overridePath != null)
                    {
                        text.Append(e.Action.actionMap.name)
                            .Append('/')
                            .Append(e.Action.name)
                            .Append('|')
                            .Append(e.Slot(s == 1))
                            .Append('|')
                            .Append(b.overridePath)
                            .Append('\n');
                    }
                }
            }

            foreach (Entry e in _entries)
            {
                if (e.Pad >= 0 && e.Action.bindings[e.Pad].overridePath is { } pad)
                {
                    text.Append(e.Action.actionMap.name)
                        .Append('/')
                        .Append(e.Action.name)
                        .Append('|')
                        .Append(e.Pad)
                        .Append('|')
                        .Append(pad)
                        .Append('\n');
                }
            }

            return text.ToString();
        }

        /// <summary>Replaces every changed key with the ones in <paramref name="saved"/> (from <see cref="Serialize"/>). Lines it cannot read are
        /// skipped.</summary>
        public void Deserialize(string saved)
        {
            Asset.RemoveAllBindingOverrides();
            foreach (string line in (saved ?? "").Split('\n'))
            {
                string[] part = line.Split('|');
                if (part.Length != 3 || !int.TryParse(part[1], out int index))
                {
                    continue;
                }

                InputAction action = Asset.FindAction(part[0]);
                if (action == null || index < 0 || index >= action.bindings.Count)
                {
                    continue;
                }

                action.ApplyBindingOverride(index, part[2]);
            }
        }
    }
}
