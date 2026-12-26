using Idukki.Player;
using UnityEngine;

namespace Idukki.Audio
{
    /// <summary>
    /// The player's footsteps: a handful of short sounds made in code (a dull heel thump and a brush of grit), never the same one twice
    /// running and never at quite the same pitch, so a walk does not sound like a loop.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class FootstepAudio : MonoBehaviour
    {
        const int Variations = 6;
        [SerializeField] PlayerWalker _walker;
        AudioSource _source; AudioClip[] _steps; int _last = -1;

        public void Configure(PlayerWalker walker) => _walker = walker;

        void Awake()
        {
            _source = GetComponent<AudioSource>(); _source.playOnAwake = false; _source.spatialBlend = 0f;
            int rate = AudioSettings.outputSampleRate; _steps = new AudioClip[Variations];
            for (int i = 0; i < Variations; i++) { float[] data = Make(rate, (uint)(i * 7919 + 13)); _steps[i] = AudioClip.Create("SFX_Foot_Step_" + i, data.Length, 1, rate, false); _steps[i].SetData(data, 0); }
        }

        void OnEnable() { if (_walker) _walker.Footstep += Play; }
        void OnDisable() { if (_walker) _walker.Footstep -= Play; }

        void Play(float weight)
        {
            int pick = Random.Range(0, Variations - 1); if (pick >= _last) pick++; _last = pick;        // any but the one just played
            _source.pitch = Random.Range(0.92f, 1.08f); _source.PlayOneShot(_steps[pick], Mathf.Lerp(0.25f, 0.8f, weight));
        }

        /// <summary>One footfall, about a fifth of a second: a low thump that dies fast, with filtered noise for the ground under the sole.</summary>
        public static float[] Make(int rate, uint seed)
        {
            int n = rate / 5; var data = new float[n]; uint noise = seed * 2654435761u + 1u; float low = 0f, band = 0f;
            float thumpHz = 70f + seed % 5 * 6f, gritHz = 1500f + seed % 7 * 180f, f = 2f * Mathf.Sin(Mathf.PI * gritHz / rate);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate; noise ^= noise << 13; noise ^= noise >> 17; noise ^= noise << 5; float white = (noise & 0xFFFFFF) / 8388608f - 1f;
                low += f * band; float high = white - low - band / 1.2f; band += f * high;                  // band-passed noise: grit
                float thump = Mathf.Sin(2f * Mathf.PI * thumpHz * t * (1f - t * 1.5f)) * Mathf.Exp(-t * 38f);
                float grit = band * Mathf.Exp(-t * 26f) * Mathf.Min(1f, t * 400f);
                data[i] = (thump * 0.55f + grit * 0.30f) * Mathf.Min(1f, i / 32f);
            }
            return data;
        }
    }
}
