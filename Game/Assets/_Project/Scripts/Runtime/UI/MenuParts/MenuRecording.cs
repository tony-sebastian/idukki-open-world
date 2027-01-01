using Idukki.DevTools;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>Settings, Graphics: starts a recording of the play and stops it again.</summary>
    sealed class MenuRecording
    {
        readonly Button _button;
        readonly Button _measure;
        readonly Toggle _tries;
        readonly Label _status;
        readonly System.Action _close;

        /// <param name="close">Closes the menu, so that he can play.</param>
        public MenuRecording(VisualElement root, MenuForm form, System.Action close)
        {
            _close = close;
            _measure = root.Q<Button>("measure");
            _status = root.Q<Label>("record-status");
            _tries = root.Q<Toggle>("record-tries");
            _button = form.Click("record", Press);
        }

        /// <summary>The button says what a press does; the two measurements are never done at once.</summary>
        public void Show()
        {
            bool goes = RideRecorder.Instance;
            _button.text = goes ? "Stop and save" : "Start recording";
            _measure.SetEnabled(!goes);
            _tries.SetEnabled(!goes);
        }

        void Press()
        {
            if (RideRecorder.Instance)
            {
                _status.text = "Saved: " + RideRecorder.Instance.Stop();
                Show();
                return;
            }

            _status.text = "";
            RideRecorder.Begin(_tries.value);
            _close();
        }
    }
}
