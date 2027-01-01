using System;
using System.Linq;
using Idukki.Controls;
using Idukki.Core;
using Idukki.Diagnostics;
using Idukki.Rendering;
using Idukki.Rules.Diagnostics;
using Idukki.Rules.Picture;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Idukki.DevTools
{
    /// <summary>
    /// Records a whole ride while he plays as he likes: started and stopped in Settings > Graphics (the owner, 2027-01-01). Every second it writes what the
    /// pictures cost, where he is and what he does, and between them every event: getting in, a teleport, a talk, a button. Now and then it leaves one part of
    /// the picture out for a second (<see cref="RideTrials"/>). What the record says is a rule (<see cref="RideRecord"/>); this only hands over.
    /// </summary>
    public sealed partial class RideRecorder : MonoBehaviour
    {
        const float Settles = 0.25f; // what is switched comes into force in these seconds
        const int DraftEvery = 10;
        const int WarmthEvery = 60;

        readonly RideRecord _record = new RideRecord(AutomaticLevel.AtLeast);
        PictureMeter _meter;
        RideWitness _witness;
        string[] _heading;
        string _without;
        Action<bool> _there;
        float _passed;
        int _parts;
        int _drafted;

        /// <summary>The recording that goes on, or null.</summary>
        [AutoStaticsCleanup]
        public static RideRecorder Instance { get; private set; }

        /// <summary>How long the recording that goes on has gone; less than nothing when none does.</summary>
        public static float Now => Instance ? Instance.Seconds : -1f;

        /// <summary>How long he has been recorded.</summary>
        public float Seconds => _record.Seconds + _passed;

        /// <param name="tries">Also leaves out one part of the picture now and then, to see what it costs.</param>
        public static void Begin(bool tries)
        {
            if (Instance)
            {
                return;
            }

            Instance = new GameObject("Ride Recorder").AddComponent<RideRecorder>();
            DontDestroyOnLoad(Instance.gameObject);
            Instance._parts = tries ? CostParts.Always().Count() : 0;
        }

        /// <summary>Ends it and keeps the file.</summary>
        /// <returns>Where the file lies, in words for the player.</returns>
        public string Stop()
        {
            PutBack();
            Instance = null;
            string text = string.Join("\n", _heading.Concat(_record.Lines()).Append("").Append("Warmth after: " + Warmth.Now()));
            string where = SavedFile.Keep($"recording {DateTime.Now:yyyy-MM-dd HH.mm.ss} {CostHeading.Commit}.txt", text);
            RideDraft.Drop();
            Destroy(gameObject);
            return where;
        }

        void Awake()
        {
            _meter = new PictureMeter();
            _witness = new RideWitness();
            _heading = CostHeading
                .Lines()
                .Append(
                    $"Frame limit: {Application.targetFrameRate} (-1 is none); the game runs as he plays it, nothing is set free for the recording"
                )
                .ToArray();
            RideDraft.Drop();
            RideDraft.Add(_heading);
            GameLog.Said += OnSaid;
            foreach (InputActionMap map in GameControls.Instance.Asset.actionMaps)
            {
                map.actionTriggered += OnAction;
            }
        }

        void OnDestroy()
        {
            PutBack();
            GameLog.Said -= OnSaid;
            foreach (InputActionMap map in GameControls.Instance.Asset.actionMaps)
            {
                map.actionTriggered -= OnAction;
            }

            _meter.Dispose();
        }

        void OnApplicationQuit()
        {
            if (Instance == this)
            {
                Stop();
            }
        }

        void Update()
        {
            if (GameState.MenuOpen)
            {
                StartTheSecondAnew();
                return;
            }

            _passed += Time.unscaledDeltaTime;
            if (_there == null || _passed > Settles)
            {
                _meter.Picture();
            }

            if (_passed >= 1f)
            {
                EndTheSecond();
            }
        }

        // In a menu the world stands still: what was measured of this second is thrown away.
        void StartTheSecondAnew()
        {
            PutBack();
            _without = null;
            _passed = 0f;
            _meter.Clear();
        }

        void EndTheSecond()
        {
            float measured = _there == null ? _passed : _passed - Settles;
            _record.Add(
                new RideSecond(
                    _record.Seconds,
                    _witness.Scene(),
                    Mathf.RoundToInt(_meter.Frames / measured),
                    _meter.Worst,
                    _meter.Cost,
                    _meter.Garbage,
                    _without
                )
            );
            StartTheSecondAnew();
            _without = RideTrials.PutsBack(_record.Seconds) && _parts > 0 ? "" : null;
            LeaveOut(RideTrials.Part(_record.Seconds, _parts));
            NowAndThen();
        }

        void LeaveOut(int part)
        {
            if (part < 0)
            {
                return;
            }

            (_without, _there) = CostParts.Always().ElementAt(part);
            _there(false);
        }

        void PutBack()
        {
            _there?.Invoke(true);
            _there = null;
        }

        void NowAndThen()
        {
            if (_record.Seconds % WarmthEvery == 0)
            {
                _record.Note(Seconds, "warmth: " + Warmth.Now());
            }

            if (_record.Seconds % DraftEvery == 0)
            {
                RideDraft.Add(_record.Everything(_drafted).ToList());
                _drafted = _record.Seconds;
            }
        }

        void OnSaid(string area, string text)
        {
            if (RideRecord.Keeps(area))
            {
                _record.Note(Seconds, $"{area}: {text}");
            }
        }

        void OnAction(InputAction.CallbackContext did)
        {
            if (did.performed && did.action.type == InputActionType.Button)
            {
                _record.Note(Seconds, "pressed " + did.action.name);
            }
        }
    }
}
