using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.People
{
    /// <summary>A person as he is seen and run into: what is drawn of him, his shadow, his movements, and the space he takes up.</summary>
    sealed class PersonBody
    {
        static readonly int SpeedId = Animator.StringToHash("Speed");
        static readonly int DrivingId = Animator.StringToHash("Driving");

        readonly Animator _animator;
        readonly Renderer[] _renderers;
        readonly Collider _own;
        readonly FootPlacement _feet;
        bool _shadow = true;

        public PersonBody(GameObject person)
        {
            _animator = person.GetComponent<Animator>();
            _renderers = person.GetComponentsInChildren<Renderer>();
            _own = person.GetComponent<Collider>();
            _feet = person.GetComponent<FootPlacement>();
        }

        public Animator Animator => _animator;

        public Collider Own => _own;

        /// <summary>Near enough to be drawn.</summary>
        public bool Shown { get; private set; } = true;

        /// <summary>Whether his bones, a human's, are moved in this picture.</summary>
        public bool Moves => _animator.isHuman && (_animator.cullingMode == AnimatorCullingMode.AlwaysAnimate || Seen);

        bool Seen => _renderers.Length > 0 && _renderers[0].isVisible;

        public void Draw(bool shown)
        {
            if (shown == Shown) return;
            Shown = shown;
            foreach (Renderer r in _renderers) r.enabled = shown;
        }

        public void CastShadow(bool casts)
        {
            if (casts == _shadow) return;
            _shadow = casts;
            foreach (Renderer r in _renderers) r.shadowCastingMode = casts ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        /// <summary>What others can run into, and feet that feel the ground.</summary>
        public void Takes(bool space)
        {
            LetsThrough(!space);
            Feel(space);
        }

        public void LetsThrough(bool through)
        {
            if (_own) _own.enabled = !through;
        }

        public void Feel(bool ground)
        {
            if (_feet) _feet.enabled = ground;
        }

        public void Plant(bool feet)
        {
            if (_feet) _feet.Planted = feet;
        }

        /// <summary>His legs go with his speed over the ground.</summary>
        public void Walk(float speed, float clipRate)
        {
            _animator.SetFloat(SpeedId, speed);
            _animator.speed = clipRate;
        }

        /// <summary>Moved by Unity every picture, or by his own turn every few.</summary>
        public void MovedEveryPicture(bool every)
        {
            if (_animator.enabled != every) _animator.enabled = every;
        }

        /// <summary>Moved whether he is seen or not: a death is played to its end.</summary>
        public void MovedUnseen(bool unseen)
        {
            _animator.cullingMode = unseen ? AnimatorCullingMode.AlwaysAnimate : AnimatorCullingMode.CullCompletely;
        }

        public void Drive(bool drives)
        {
            _animator.SetBool(DrivingId, drives);
            _animator.Play(drives ? "Drive" : "Locomotion");
        }

        public void Play(string clip, float fade, float from = 0f)
        {
            _animator.CrossFadeInFixedTime(clip, fade, 0, from);
        }

        /// <summary>A clip that cannot wait for his turn.</summary>
        public void PlayNow(string clip, float fade, float from = 0f)
        {
            _animator.enabled = true;
            _animator.speed = 1f;
            Play(clip, fade, from);
        }
    }
}
