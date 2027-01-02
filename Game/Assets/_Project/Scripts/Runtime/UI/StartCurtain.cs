using System;
using Idukki.Controls;
using Idukki.Core;
using Idukki.Diagnostics;
using Idukki.Player;
using Idukki.Rendering;
using Idukki.Rules;
using Idukki.Rules.Display;
using Idukki.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>
    /// The game's name over the picture at the start, without a sound, until the world is there and the level of graphics is found. When what comes is the
    /// rule's (Rules/Display/StartUp). Meanwhile the eye stands in his yard, not in his room: what is measured is what he will see outside.
    /// </summary>
    [RequireComponent(typeof(UIDocument)), DefaultExecutionOrder(30000)]
    public sealed class StartCurtain : MonoBehaviour
    {
        const float EyeOverTheYard = 2.6f;
        const float LooksDown = 4f;

        readonly StartUp _start = new StartUp();
        VisualElement _sheet;
        VisualElement _gone;
        float _began;

        // Tests, pictures and measurements begin at once; -idukki-curtain shows it there as well.
        static bool Wanted
        {
            get
            {
                string[] options = Environment.GetCommandLineArgs();
                bool asked = Array.IndexOf(options, "-idukki-curtain") >= 0;
                bool tool = Application.isBatchMode || Array.Exists(options, o => o is "-idukki-shot" or "-idukki-cost");
                return asked || !tool;
            }
        }

        void OnEnable()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            if (root == null)
            {
                return;
            }

            root.style.flexGrow = 1;
            _sheet = root.Q("sheet");
            _gone = root.Q("gone");
            root.Q<Label>("game").text = GameName.Title.ToUpperInvariant();
            GameState.Starting = Wanted;
            if (!GameState.Starting)
            {
                gameObject.SetActive(false);
                return;
            }

            _began = Time.realtimeSinceStartup;
            AudioListener.volume = 0f;
            GameControls.Instance.Paused = true;
        }

        void Update()
        {
            StartUp.Stage was = _start.Now;
            QualityLevels levels = QualityLevels.Instance;
            _start.Step(WorldStreamer.Instance && WorldStreamer.Instance.Settled, levels && levels.Found, Time.unscaledDeltaTime);
            if (levels)
            {
                levels.AtTheStart(_start.Measures);
            }

            _gone.style.width = Length.Percent(_start.Progress * 100f);
            _sheet.style.opacity = _start.Covers;
            AudioListener.volume = 1f - _start.Covers;
            if (was != _start.Now)
            {
                Tell(levels);
            }

            if (_start.Now == StartUp.Stage.Done)
            {
                Lift(levels);
            }
        }

        // After the camera that goes with him has taken its place.
        void LateUpdate()
        {
            PlayerSession he = PlayerSession.Instance;
            Camera eye = Camera.main;
            if (_start.Now is StartUp.Stage.Round or StartUp.Stage.Level && he && he.FirstVehicle && eye)
            {
                Vector3 yard = he.FirstVehicle.transform.position + Vector3.up * EyeOverTheYard;
                eye.transform.SetPositionAndRotation(yard, Quaternion.Euler(LooksDown, _start.Heading, 0f));
            }
        }

        void Tell(QualityLevels levels)
        {
            string level = levels ? QualityLevels.NameOf(levels.Current) : "no level";
            GameLog.Note("start", $"{_start.Now} after {Time.realtimeSinceStartup - _began:0.0} s, {level}");
        }

        void Lift(QualityLevels levels)
        {
            if (levels)
            {
                levels.StartIsOver();
            }

            GameState.Starting = false;
            GameControls.Instance.Paused = false;
            gameObject.SetActive(false);
        }
    }
}
