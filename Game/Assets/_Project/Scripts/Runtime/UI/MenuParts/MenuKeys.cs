using System;
using System.Collections.Generic;
using OpenWorld.Controls;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>Settings, Controls: every key and gamepad button the player can change. A press on one waits for the new one.</summary>
    sealed class MenuKeys
    {
        [NoAutoStaticsCleanup]
        static readonly Dictionary<ControlContext, string> Groups = new Dictionary<ControlContext, string>
        {
            { ControlContext.Driving, "At the wheel" },
            { ControlContext.OnFoot, "On foot" },
        };

        readonly GameControls _controls;
        readonly Action _clicked;
        readonly List<(GameControls.Entry Entry, bool Alternate, Button Button)> _keys =
            new List<(GameControls.Entry Entry, bool Alternate, Button Button)>();
        readonly List<(GameControls.Entry Entry, Button Button)> _pads = new List<(GameControls.Entry Entry, Button Button)>();
        InputActionRebindingExtensions.RebindingOperation _listening;
        int _endedOn = -1;

        public MenuKeys(ScrollView list, GameControls controls, Action clicked)
        {
            _controls = controls;
            _clicked = clicked;
            list.Clear();
            ControlContext? group = null;
            foreach (GameControls.Entry entry in controls.Rebindable)
            {
                if (group != entry.Context)
                {
                    list.Add(Written(Groups.TryGetValue(entry.Context, out string name) ? name : "Anywhere", "keys__group"));
                }

                group = entry.Context;
                list.Add(Row(entry));
            }

            Refresh();
        }

        /// <summary>A key is being chosen, or was in this very picture: Esc then cancels that, and must not also close the page.</summary>
        public bool Busy => _listening != null || Time.frameCount == _endedOn;

        public void Refresh()
        {
            foreach ((GameControls.Entry entry, bool alternate, Button button) in _keys)
            {
                button.text = GameControls.KeyName(entry, alternate);
                button.RemoveFromClassList("key--listening");
                button.EnableInClassList("key--empty", GameControls.Path(entry, alternate).Length == 0);
            }

            foreach ((GameControls.Entry entry, Button button) in _pads)
            {
                bool fixedOne = entry.Pad < 0;
                button.text = fixedOne ? "Stick or trigger" : GameControls.PadName(entry);
                button.SetEnabled(!fixedOne);
                button.RemoveFromClassList("key--listening");
            }
        }

        public void Stop()
        {
            InputActionRebindingExtensions.RebindingOperation was = _listening;
            _listening = null;
            was?.Cancel();
        }

        VisualElement Row(GameControls.Entry entry)
        {
            var row = new VisualElement();
            row.AddToClassList("key-row");
            row.Add(Written(entry.Label, "key-row__label"));
            foreach (bool alternate in new[] { false, true })
            {
                Button key = Key(row);
                key.clicked += () => Listen(key, "Press a key", ended => _controls.ListenForKey(entry, alternate, ended));
                _keys.Add((entry, alternate, key));
            }

            Button pad = Key(row);
            pad.AddToClassList("key--pad");
            pad.clicked += () =>
            {
                if (Gamepad.current == null)
                {
                    pad.text = "No gamepad";
                }
                else
                {
                    Listen(pad, "Press a button", ended => _controls.ListenForPad(entry, ended));
                }
            };
            _pads.Add((entry, pad));
            return row;
        }

        void Listen(Button button, string asks, Func<Action, InputActionRebindingExtensions.RebindingOperation> begin)
        {
            if (_listening != null)
            {
                return;
            }

            _clicked();
            button.text = asks;
            button.AddToClassList("key--listening");
            _listening = begin(Ended);
        }

        void Ended()
        {
            _listening = null;
            _endedOn = Time.frameCount;
            Refresh();
        }

        static Button Key(VisualElement row)
        {
            var key = new Button();
            key.AddToClassList("btn");
            key.AddToClassList("key");
            row.Add(key);
            return key;
        }

        static Label Written(string text, string look)
        {
            var label = new Label(text);
            label.AddToClassList(look);
            return label;
        }
    }
}
