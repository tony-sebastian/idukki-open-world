using OpenWorld.Core;
using OpenWorld.Rules.OnFoot;
using OpenWorld.World;
using UnityEngine;

namespace OpenWorld.Player
{
    /// <summary>
    /// The player's footsteps: recordings of real steps, chosen by what is underfoot. Never the same one twice running, and never at quite the
    /// same pitch or strength. Also the splash when he goes into the water and the strokes when he swims.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class FootstepAudio : MonoBehaviour
    {
        const float StrokeEvery = 1.15f;

        [SerializeField]
        PlayerWalker _walker;
        AudioSource _source;
        float _stroke;

        public void Configure(PlayerWalker walker) => _walker = walker;

        void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
        }

        void OnEnable()
        {
            if (!_walker)
            {
                return;
            }

            _walker.Footstep += Step;
            _walker.Splash += Splash;
        }

        void OnDisable()
        {
            if (!_walker)
            {
                return;
            }

            _walker.Footstep -= Step;
            _walker.Splash -= Splash;
        }

        /// <summary>The ground he last stepped on. For tests.</summary>
        public string LastGround { get; private set; } = "";

        void Step(float weight)
        {
            LastGround = Ground.Kind(_walker.transform.position, _walker.WaterDepth);
            SoundSet sounds = SoundSet.Instance;
            if (!sounds)
            {
                return;
            }

            AudioClip clip = sounds.Pick("Step_" + LastGround);
            if (!clip)
            {
                return;
            }

            _source.pitch = Random.Range(0.94f, 1.06f);
            _source.PlayOneShot(clip, Mathf.Lerp(0.22f, 0.75f, weight) * Random.Range(0.88f, 1f));
            if (weight > 0.92f)
            {
                _source.PlayOneShot(sounds.Pick("Step_" + LastGround), 0.6f); // a landing is both feet
            }
        }

        void Splash(float speed)
        {
            Vector3 at = _walker.transform.position;
            if (OpenWorld.World.WaterMap.Find(at, out float top))
            {
                at.y = top;
            }

            OpenWorld.World.WaterEffects.Splash(at, Mathf.Clamp01(speed / 14f));
            Sound(speed);
        }

        void Sound(float speed) =>
            EffectSounds.Play(
                speed > 3.5f ? "Splash_Big" : "Splash_Small",
                _walker.transform.position + Vector3.up,
                Mathf.Clamp01(0.35f + speed / 9f),
                6f
            );

        void Update()
        {
            if (!_walker || _walker.Now != Doing.Swimming)
            {
                _stroke = 0.3f;
                return;
            }
            float speed = new Vector2(_walker.Velocity.x, _walker.Velocity.z).magnitude;
            if (speed < 0.25f || (_stroke -= Time.deltaTime * Mathf.Lerp(0.8f, 1.5f, speed / 1.6f)) > 0f)
            {
                return;
            }

            _stroke = StrokeEvery;
            SoundSet sounds = SoundSet.Instance;
            AudioClip clip = sounds ? sounds.Pick("Swim") : null;
            if (clip)
            {
                _source.pitch = Random.Range(0.94f, 1.06f);
                _source.PlayOneShot(clip, 0.5f);
            }
        }
    }
}
