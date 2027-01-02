using OpenWorld.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OpenWorld.Vehicles
{
    /// <summary>The flashing lamps on the roof of a police jeep, red and blue in turn, and its siren, while it is after somebody.</summary>
    public sealed partial class Beacon : MonoBehaviour
    {
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        static readonly Color[] Colours = { new Color(5f, 0.15f, 0.1f), new Color(0.15f, 0.5f, 6f) };

        [SerializeField]
        Renderer[] _lamps = System.Array.Empty<Renderer>();
        MaterialPropertyBlock _look;

        [SerializeField]
        AudioClip _wail;

        [SerializeField]
        UnityEngine.Audio.AudioMixerGroup _group;
        AudioSource _siren;

        /// <summary>The police are after somebody: lights and sirens. They say so themselves.</summary>
        [AutoStaticsCleanup]
        public static bool Hunt { get; set; }

        public bool Wails => _siren && _siren.isPlaying;

        public void Configure(Renderer[] lamps, AudioClip wail, UnityEngine.Audio.AudioMixerGroup group)
        {
            _lamps = lamps;
            _wail = wail;
            _group = group;
        }

        void Wail(bool on)
        {
            if (!_wail)
            {
                return;
            }

            if (!_siren)
            {
                if (!on)
                {
                    return;
                }

                _siren = gameObject.AddComponent<AudioSource>();
                _siren.clip = _wail;
                _siren.loop = true;
                _siren.outputAudioMixerGroup = _group;
                _siren.spatialBlend = 1f;
                _siren.dopplerLevel = 0.6f;
                _siren.rolloffMode = AudioRolloffMode.Logarithmic;
                _siren.minDistance = 9f;
                _siren.maxDistance = 600f;
                _siren.volume = 0.7f;
            }
            if (on != _siren.isPlaying)
            {
                if (on)
                {
                    _siren.Play();
                }
                else
                {
                    _siren.Stop();
                }
            }
        }

        void Update()
        {
            _look ??= new MaterialPropertyBlock();
            bool on = Him.Here == null || Hunt; // alone in a picture it shows what it can
            Wail(Hunt && !GameState.MenuOpen);
            int lit = (int)(Time.time * 3.2f) % 2;
            for (int i = 0; i < _lamps.Length; i++)
            {
                _look.SetColor(Emission, on && i == lit ? Colours[i % 2] : Color.black);
                _lamps[i].SetPropertyBlock(_look);
            }
        }
    }
}
