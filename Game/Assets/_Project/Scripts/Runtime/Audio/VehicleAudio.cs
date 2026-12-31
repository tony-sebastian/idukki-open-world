using Idukki.Rendering;
using Idukki.Rules.Vehicles;
using Idukki.Vehicles;
using UnityEngine;

namespace Idukki.Audio
{
    /// <summary>
    /// Gives a vehicle its voice: feeds engine speed, pedal, gear, road speed, tyre slip, shaking and horn to a <see cref="VehicleVoice"/> and
    /// plays what it makes through this object's AudioSource, so Unity's distance, panning and mixer group still apply. A vehicle with a
    /// sound bank plays recordings; one without is generated.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class VehicleAudio : MonoBehaviour
    {
        const float SwitchOffSeconds = 3f; // long enough for the switch-off recording to finish

        [SerializeField]
        VehicleController _vehicle;

        [SerializeField]
        VehicleInput _input;

        [SerializeField]
        int _cylinders = 4;

        [SerializeField]
        VehicleSoundBank _bank;

        VehicleVoice _voice;
        AudioSource _source;
        VehicleCabin _cabin;
        volatile bool _silent;
        float _offFor = SwitchOffSeconds;
        float _reach;
        bool _away; // out of hearing

        public VehicleSoundBank Bank => _bank;

        public void Configure(VehicleController vehicle, VehicleInput input, int cylinders = 4, VehicleSoundBank bank = null)
        {
            _vehicle = vehicle;
            _input = input;
            _cylinders = cylinders;
            _bank = bank;
        }

        void Awake()
        {
            _source = GetComponent<AudioSource>();
            int rate = AudioSettings.outputSampleRate;
            uint seed = (uint)Mathf.Abs(GetEntityId().GetHashCode()) + 1u;
            _voice = _bank ? new VehicleSoundSampler(rate, _bank.Load(), seed) : new VehicleSoundSynth(rate, _cylinders, seed);
            _voice.EngineOn = false;
            _silent = true;
            if (_vehicle)
            {
                _cabin = _vehicle.GetComponent<VehicleCabin>();
            }
            // The source plays a clip of constant 1. Unity scales that by distance and pans it; OnAudioFilterRead multiplies our sound into it.
            var carrier = AudioClip.Create("Carrier", 2048, 1, rate, false);
            var ones = new float[2048];
            for (int i = 0; i < ones.Length; i++)
            {
                ones[i] = 1f;
            }

            carrier.SetData(ones, 0);
            _source.clip = carrier;
            _source.loop = true;
            _source.playOnAwake = false;
            _source.dopplerLevel = 0f;
            _source.Play();
            _reach = Hearing.Reach(_source.maxDistance, QualityLevels.Phone);
        }

        void Update()
        {
            if (!_vehicle)
            {
                return;
            }

            _voice.Rpm = _vehicle.EngineRpm;
            _voice.Load = _vehicle.Throttle01;
            _voice.SpeedKmh = _vehicle.SpeedKmh;
            _voice.Slip = _vehicle.Slip;
            _voice.Rough = _vehicle.OffTheTarmac;
            _voice.Mud = _vehicle.SoftGround;
            _voice.Wet = World.Weather.Instance ? World.Weather.Instance.Wet * (1f - _vehicle.OffTheTarmac) : 0f;
            _voice.Shake = _vehicle.Shake;
            _voice.Gear = _vehicle.Gear;
            _voice.Horn = _input && _input.HornHeld;
            _voice.EngineOn = _vehicle.Occupied && _vehicle.PowerLeft > 0f;
            Camera eye = Camera.main;
            _voice.Inside =
                eye && _cabin && (eye.transform.position - _vehicle.transform.TransformPoint(_cabin.DriverEye)).sqrMagnitude < 0.5f;
            // Nobody at the controls: once the engine has died away stop making sound at all, so a row of parked vehicles costs nothing.
            _offFor = _vehicle.Occupied ? 0f : _offFor + Time.deltaTime;

            // Too far off to be heard: none is made either. A street of vehicles all over the map took half a processor (P-0062).
            float heard = eye ? Hearing.Share(Vector3.Distance(eye.transform.position, transform.position), _reach) : 1f;
            _source.volume = heard;
            if (heard <= 0f)
            {
                _away = true;
            }
            else if (_away)
            {
                _voice.ComeIntoHearing();
                _away = false;
            }
            _silent = _offFor >= SwitchOffSeconds || _away;
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            if (_silent || _voice == null)
            {
                System.Array.Clear(data, 0, data.Length);
                return;
            }
            _voice.Render(data, channels);
        }
    }
}
