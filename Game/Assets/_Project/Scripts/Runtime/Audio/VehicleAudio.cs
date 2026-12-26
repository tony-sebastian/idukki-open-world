using Idukki.Vehicles;
using UnityEngine;

namespace Idukki.Audio
{
    /// <summary>
    /// Gives a vehicle its voice: feeds the engine speed, pedal, road speed, tyre slip and horn to a <see cref="VehicleSoundSynth"/> and
    /// plays what it generates through this object's AudioSource, so Unity's distance, panning and mixer group still apply.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class VehicleAudio : MonoBehaviour
    {
        [SerializeField] VehicleController _vehicle;
        [SerializeField] VehicleInput _input;

        VehicleSoundSynth _synth; AudioSource _source;

        public void Configure(VehicleController vehicle, VehicleInput input) { _vehicle = vehicle; _input = input; }

        void Awake()
        {
            _source = GetComponent<AudioSource>(); int rate = AudioSettings.outputSampleRate;
            _synth = new VehicleSoundSynth(rate, 4, (uint)Mathf.Abs(GetInstanceID()) + 1u);
            // The source plays a clip of constant 1. Unity scales that by distance and pans it; OnAudioFilterRead multiplies our sound into it.
            var carrier = AudioClip.Create("Carrier", 2048, 1, rate, false); var ones = new float[2048]; for (int i = 0; i < ones.Length; i++) ones[i] = 1f; carrier.SetData(ones, 0);
            _source.clip = carrier; _source.loop = true; _source.playOnAwake = false; _source.dopplerLevel = 0f; _source.Play();
        }

        void Update()
        {
            if (!_vehicle) return;
            _synth.Rpm = _vehicle.EngineRpm; _synth.Load = _vehicle.Throttle01; _synth.SpeedKmh = _vehicle.SpeedKmh; _synth.Slip = _vehicle.Slip;
            _synth.Horn = _input && _input.HornHeld;
        }

        void OnAudioFilterRead(float[] data, int channels) => _synth?.Render(data, channels);
    }
}
