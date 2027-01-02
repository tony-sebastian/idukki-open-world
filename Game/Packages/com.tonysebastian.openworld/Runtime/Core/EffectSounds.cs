using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Audio;

namespace OpenWorld.Core
{
    /// <summary>
    /// Plays one-off sounds somewhere in the world (a crash, a splash, a door) from a small pool of sources, so nothing is created while playing.
    /// When all are busy the oldest gives way.
    /// </summary>
    public sealed partial class EffectSounds : MonoBehaviour
    {
        const int Voices = 14;

        [SerializeField]
        SoundSet _sounds;

        [SerializeField]
        AudioMixerGroup _group;

        AudioSource[] _pool;
        int _next;

        [AutoStaticsCleanup]
        public static EffectSounds Instance { get; private set; }
        public SoundSet Sounds => _sounds;

        /// <summary>The last group asked for. For tests.</summary>
        [AutoStaticsCleanup]
        public static string LastPlayed { get; private set; } = "";

        public void Configure(SoundSet sounds, AudioMixerGroup group)
        {
            _sounds = sounds;
            _group = group;
        }

        void Awake()
        {
            Instance = this;
            SoundSet.Instance = _sounds;
            _pool = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                AudioSource s = new GameObject("Voice " + i).AddComponent<AudioSource>();
                s.transform.SetParent(transform, false);
                s.playOnAwake = false;
                s.outputAudioMixerGroup = _group;
                s.spatialBlend = 1f;
                s.dopplerLevel = 0f;
                s.rolloffMode = AudioRolloffMode.Logarithmic;
                _pool[i] = s;
            }
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>Plays a recording of a group at a place. <paramref name="near"/> is the distance in metres up to which it is heard at full
        /// strength.</summary>
        public static void Play(string group, Vector3 at, float volume = 1f, float near = 4f, float pitchSpread = 0.06f)
        {
            LastPlayed = group;
            if (!Instance || !Instance._sounds)
            {
                return;
            }

            AudioClip clip = Instance._sounds.Pick(group);
            if (!clip)
            {
                return;
            }

            AudioSource[] pool = Instance._pool;
            AudioSource s = pool[Instance._next];
            for (int i = 0; i < pool.Length; i++)
            {
                AudioSource free = pool[(Instance._next + i) % pool.Length];
                if (!free.isPlaying)
                {
                    s = free;
                    break;
                }
            }
            Instance._next = (Instance._next + 1) % pool.Length;
            s.Stop();
            s.transform.position = at;
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume);
            s.minDistance = near;
            s.maxDistance = near * 60f;
            s.pitch = Random.Range(1f - pitchSpread, 1f + pitchSpread);
            s.Play();
        }
    }
}
