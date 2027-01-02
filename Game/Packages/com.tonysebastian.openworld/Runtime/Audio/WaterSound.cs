using OpenWorld.Core;
using OpenWorld.World;
using UnityEngine;
using UnityEngine.Audio;

namespace OpenWorld.Audio
{
    /// <summary>
    /// Running water, heard from where it runs: a brook close by, a river from further off, a fall from furthest. Each of the three voices sits at the nearest
    /// water of its kind and moves along the bank with the listener. Steeper and wider water is louder; a still lake makes no sound.
    /// </summary>
    public sealed class WaterSound : MonoBehaviour
    {
        public enum Kind
        {
            Brook,
            River,
            Falls,
        }

        static readonly float[] ReachOf = { 32f, 95f, 150f };
        static readonly float[] Loudness = { 0.30f, 0.50f, 0.70f };
        const float BrookHalfWidth = 1.6f;
        const float LakeHalfWidth = 18f;
        const float FallsSlope = 0.38f;
        const float LookEvery = 0.35f;

        [SerializeField]
        AudioClip[] _clips;

        [SerializeField]
        AudioMixerGroup _group;
        readonly AudioSource[] _voices = new AudioSource[3];
        readonly float[] _want = new float[3];
        readonly Vector3[] _at = new Vector3[3];
        float _next;

        public void Configure(AudioMixerGroup group, AudioClip brook, AudioClip river, AudioClip falls)
        {
            _group = group;
            _clips = new[] { brook, river, falls };
        }

        /// <summary>How loud a kind of water is now at its source, 0 when there is none within reach.</summary>
        public float Level(Kind kind) => _voices[(int)kind] ? _voices[(int)kind].volume : 0f;

        public Vector3 Place(Kind kind) => _at[(int)kind];

        /// <summary>What a stretch of water sounds like, from half its width and how much it falls per metre; false for still water.</summary>
        public static bool Sounds(float halfWidth, float slope, out Kind kind, out float volume)
        {
            kind =
                slope > FallsSlope ? Kind.Falls
                : halfWidth < BrookHalfWidth ? Kind.Brook
                : Kind.River;
            volume = 0f;
            if (halfWidth > LakeHalfWidth && slope < 0.002f)
            {
                return false;
            }

            volume =
                Loudness[(int)kind] * Mathf.Clamp01(0.45f + Mathf.Clamp01(slope / 0.12f) * 0.35f + Mathf.Clamp01(halfWidth / 7f) * 0.2f);
            return true;
        }

        void Awake()
        {
            for (int i = 0; i < 3; i++)
            {
                var s = new GameObject(((Kind)i).ToString()).AddComponent<AudioSource>();
                s.transform.SetParent(transform, false);
                _voices[i] = s;
                s.clip = _clips[i];
                s.loop = true;
                s.playOnAwake = false;
                s.outputAudioMixerGroup = _group;
                s.spatialBlend = 1f;
                s.spread = 70f;
                s.dopplerLevel = 0f;
                s.rolloffMode = AudioRolloffMode.Custom;
                s.maxDistance = ReachOf[i];
                s.minDistance = 2f;
                s.volume = 0f;
                // Loud at the bank, a third of it at a third of the way, nothing at the edge.
                s.SetCustomCurve(
                    AudioSourceCurveType.CustomRolloff,
                    new AnimationCurve(
                        new Keyframe(0f, 1f, 0f, -2.2f),
                        new Keyframe(0.33f, 0.36f, -1f, -1f),
                        new Keyframe(1f, 0f, -0.15f, 0f)
                    )
                );
            }
        }

        void Update()
        {
            Camera ears = Camera.main;
            if (GameState.MenuOpen || !ears)
            {
                return;
            }

            float dt = Time.deltaTime;
            Vector3 me = ears.transform.position;
            if ((_next -= dt) <= 0f)
            {
                _next = LookEvery;
                Look(me);
            }
            for (int i = 0; i < 3; i++)
            {
                AudioSource s = _voices[i];
                s.volume = Mathf.MoveTowards(s.volume, _want[i], dt * 0.5f);
                s.transform.position =
                    (s.transform.position - _at[i]).sqrMagnitude > 60f * 60f
                        ? _at[i]
                        : Vector3.Lerp(s.transform.position, _at[i], 1f - Mathf.Exp(-4f * dt));
                if (s.volume > 0f && !s.isPlaying)
                {
                    s.time = Random.value * s.clip.length * 0.9f;
                    s.Play();
                }
                else if (s.volume <= 0f && s.isPlaying)
                {
                    s.Stop();
                }
            }
        }

        void Look(Vector3 me)
        {
            float near0 = float.MaxValue;
            float near1 = float.MaxValue;
            float near2 = float.MaxValue;
            _want[0] = _want[1] = _want[2] = 0f;
            foreach (WaterMap map in WaterMap.All)
            {
                map.Around(me, ReachOf[2], (p, slope) =>
                {
                    float d = new Vector2(p.x - me.x, p.z - me.z).magnitude;
                    d = Mathf.Sqrt(Mathf.Pow(Mathf.Max(0f, d - p.w), 2f) + (p.y - me.y) * (p.y - me.y));
                    if (!Sounds(p.w, slope, out Kind kind, out float volume))
                    {
                        return;
                    }

                    int k = (int)kind;
                    if (d > ReachOf[k])
                    {
                        return;
                    }

                    ref float near = ref near0;
                    if (k == 1)
                    {
                        near = ref near1;
                    }
                    else if (k == 2)
                    {
                        near = ref near2;
                    }

                    if (d >= near)
                    {
                        return;
                    }

                    near = d;
                    _want[k] = volume;
                    _at[k] = new Vector3(p.x, p.y, p.z);
                });
            }
        }
    }
}
