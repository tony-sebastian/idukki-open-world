using System.Collections.Generic;
using Idukki.Rules.World;
using OpenWorld.People;
using OpenWorld.Rules.World;
using UnityEngine;

namespace Idukki.People
{
    /// <summary>
    /// One of a drum troupe: the chenda hangs before him from his shoulder and he strikes its upper hide with two sticks, or he brings a pair of cymbals
    /// together. His arms are led by the beats of the music (Life/Festival): a hand goes up as far as the time to its next stroke allows and is down on the
    /// beat (Rules/World/DrummersHand). Legs and trunk keep the standing animation. In a fright the drum is let go.
    /// </summary>
    [RequireComponent(typeof(Person))]
    public sealed class Drummer : MonoBehaviour
    {
        const float Lean = 14f;
        const float HalfDrum = 0.28f;
        const float StickLength = 0.285f;

        // In his own space, metres: the middle of the drum's upper hide, and where cymbals meet.
        static readonly Vector3 Hide = new Vector3(0f, 0.95f, 0.41f);
        static readonly Vector3 Meet = new Vector3(0f, 1.17f, 0.34f);

        [SerializeField]
        Beats _festival;

        [SerializeField]
        Transform _drum;

        [SerializeField]
        Transform _right;

        [SerializeField]
        Transform _left;

        [SerializeField]
        Material _cloth;

        [SerializeField]
        int _every = 2;

        [SerializeField]
        int _shift;

        [SerializeField]
        float _least;

        readonly List<Renderer> _things = new List<Renderer>();
        Person _person;
        Animator _animator;
        DrummersArm[] _arms;
        DrumStrap _strap;
        Transform _neck;
        float _nod;

        public bool HasDrum => _drum;

        bool Moves => _animator.enabled || _animator.cullingMode == AnimatorCullingMode.AlwaysAnimate;

        public void Configure(
            Beats festival,
            Transform drum,
            Transform right,
            Transform left,
            int every,
            int shift,
            float least,
            Material cloth
        )
        {
            _festival = festival;
            _drum = drum;
            _right = right;
            _left = left;
            _every = every;
            _shift = shift;
            _least = least;
            _cloth = cloth;
        }

        /// <summary>How far the tip of a stick is above the hide it strikes, or how far the cymbals are apart. For tests.</summary>
        public float Gap(bool right)
        {
            if (!_drum)
            {
                return Vector3.Distance(_right.position, _left.position);
            }

            Transform stick = right ? _right : _left;
            return Vector3.Dot(stick.TransformPoint(0f, StickLength, 0f) - (_drum.position + _drum.up * HalfDrum), _drum.up);
        }

        void Awake()
        {
            _person = GetComponent<Person>();
            _person.Busy = true;
            _animator = GetComponent<Animator>();
            enabled = _animator.isHuman;
            if (!enabled)
            {
                return;
            }

            _neck = _animator.GetBoneTransform(HumanBodyBones.Neck);
            _arms = new[] { new DrummersArm(_animator, true), new DrummersArm(_animator, false) };
            _things.Add(_right.GetComponent<Renderer>());
            _things.Add(_left.GetComponent<Renderer>());
            if (_drum)
            {
                _things.Add(_drum.GetComponent<Renderer>());
            }
        }

        void LateUpdate()
        {
            bool can = !(_person.Dead || _person.Down || _person.Afraid || _person.Fights);
            bool shown = can && _person.Shown;
            _person.Busy = can;
            foreach (Renderer r in _things)
            {
                if (r.enabled != shown)
                {
                    r.enabled = shown;
                }
            }

            if (shown && Moves)
            {
                Play();
            }
        }

        void Play()
        {
            if (_drum)
            {
                HangTheDrum();
            }

            float rings = 0f;
            foreach (DrummersArm arm in _arms)
            {
                float up = DrummersHand.Rests;
                if (Next(arm, out Stroke stroke))
                {
                    up = DrummersHand.Height(stroke);
                    rings = Mathf.Max(rings, DrummersHand.Rings(stroke));
                }

                if (_drum)
                {
                    Strike(arm, up);
                }
                else
                {
                    Clash(arm, up);
                }
            }

            // He looks at his hands and keeps time with his head.
            _nod = Mathf.Lerp(_nod, rings, 1f - Mathf.Exp(-16f * Time.deltaTime));
            if (_neck)
            {
                _neck.rotation = Quaternion.AngleAxis(4f + 7f * _nod, transform.right) * _neck.rotation;
            }
        }

        bool Next(DrummersArm arm, out Stroke stroke)
        {
            stroke = default;
            (int every, int from) = DrummersHand.Beats(_drum, arm.Side < 0f, _every, _shift);
            if (!_festival || !_festival.Beat(every, from, _least, out float since, out float until, out float force))
            {
                return false;
            }

            stroke = new Stroke(since, until, force);
            return true;
        }

        void HangTheDrum()
        {
            Quaternion hang = transform.rotation * Quaternion.Euler(-Lean, 0f, 0f);
            _drum.SetPositionAndRotation(In(Hide) - hang * Vector3.up * HalfDrum, hang);
            if (!_cloth || !_neck)
            {
                return;
            }

            if (_strap == null)
            {
                _strap = new DrumStrap(transform, _neck, _drum, _cloth);
                _things.Add(_strap.Band);
            }

            _strap.Lie(transform.rotation);
        }

        void Strike(DrummersArm arm, float up)
        {
            Quaternion turn = transform.rotation;
            float size = transform.localScale.y;
            Vector3 tip =
                _drum.position
                + _drum.up * (HalfDrum + 0.012f + up * 1.25f)
                + _drum.right * (arm.Side * 0.045f * size)
                + _drum.forward * (0.02f * size);
            Vector3 fist =
                _drum.position + _drum.up * (HalfDrum + 0.085f + up * 0.55f) + turn * new Vector3(arm.Side * 0.17f, 0.02f, -0.17f) * size;
            Vector3 along = (tip - fist).normalized;
            Vector3 fingers = Vector3.ProjectOnPlane(turn * new Vector3(arm.Side * 0.35f, -0.75f, 0.55f), along).normalized;
            arm.Hold(fist, turn * new Vector3(arm.Side * 0.42f, -0.8f, -0.55f), fingers, along);
            Held(arm).SetPositionAndRotation(tip - along * StickLength, Quaternion.FromToRotation(Vector3.up, along) * turn);
        }

        // Each fist holds its cymbal by the cord behind it; they meet flat, a little turned against each other.
        void Clash(DrummersArm arm, float up)
        {
            Quaternion turn = transform.rotation;
            Vector3 plate = In(Meet) + turn * new Vector3(arm.Side * (0.004f + up * 0.8f), 0f, 0f);
            Vector3 fist = plate + turn * new Vector3(arm.Side * 0.085f, 0f, -0.01f);
            Vector3 fingers = (turn * new Vector3(-arm.Side * 0.1f, 0.15f, 1f)).normalized;
            arm.Hold(fist, turn * new Vector3(arm.Side * 0.7f, -0.8f, -0.55f), fingers, turn * Vector3.up);
            Quaternion faces = Quaternion.Euler(0f, arm.Side > 0f ? 180f : 0f, 0f) * Quaternion.Euler(0f, 0f, 4f + up * 60f);
            Held(arm).SetPositionAndRotation(plate, turn * faces);
        }

        Transform Held(DrummersArm arm) => arm.Side > 0f ? _right : _left;

        Vector3 In(Vector3 own) => transform.position + transform.rotation * (own * transform.localScale.y);
    }
}
