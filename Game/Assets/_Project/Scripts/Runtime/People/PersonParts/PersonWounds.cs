using Idukki.Audio;
using Idukki.Combat;
using Idukki.Core;
using Idukki.Rules.People;
using UnityEngine;

namespace Idukki.People
{
    /// <summary>
    /// What harms him, as it is seen and heard: he reels, falls, lies, gets up or dies, bleeds and cries out. What comes of a blow is the rule's
    /// (Rules/People/PersonHealth); a child is never harmed.
    /// </summary>
    sealed class PersonWounds
    {
        const float SlowsDown = 11f;          // metres a second, every second, over the ground
        const float FallsFor = 1.35f;
        const float ThrownFallsFor = 0.9f;

        readonly Transform _he;
        readonly PersonBody _body;
        readonly PersonLegs _legs;
        readonly string _cry;
        Vector3 _thrown;
        float _fallen;

        public PersonWounds(Transform he, PersonBody body, PersonLegs legs, bool woman)
        {
            _he = he;
            _body = body;
            _legs = legs;
            _cry = woman ? "Hurt_Woman" : "Hurt_Man";
        }

        Vector3 Chest => _he.position + Vector3.up * 1.25f;

        public void Cry(float height, float loud, float near) => EffectSounds.Play(_cry, _he.position + Vector3.up * height, loud, near);

        /// <summary>He staggers, until he stands steady again. Returns whether he still did.</summary>
        public bool Reels(PersonHealth health, float dt)
        {
            if (health.Reeling <= 0f) return false;
            _body.Animator.speed = 1f;
            if (health.Steadies(dt)) _body.Play("Locomotion", 0.15f);
            return true;
        }

        public void Reel(string clip)
        {
            _body.Animator.enabled = true;
            _body.Play(clip, 0.05f);
        }

        /// <summary>Cut, and alive.</summary>
        public void Cut(Vector3 at, Vector3 way)
        {
            Bleed(at, way, 0.45f);
            Cry(1.25f, 1f, 5f);
            Reel("Struck");
        }

        public void DieOfACut(Vector3 at, Vector3 way, bool beheaded)
        {
            Die(0.1f, 0f);
            _fallen = FallsFor;
            if (beheaded && GameSettings.Gore)
            {
                Behead(way);
                return;
            }

            Bleed(at, way, 0.9f);
            Cry(1.25f, 1f, 5f);
        }

        public void DieOfAVehicle(Vector3 velocity)
        {
            _thrown = velocity * 0.6f;
            Die(0.05f, 0.25f);
            _fallen = ThrownFallsFor;
        }

        /// <summary>He goes down and will get up again.</summary>
        /// <param name="thrown">The speed he is thrown with; none when he is knocked down where he stands.</param>
        public void Fall(Vector3 thrown)
        {
            _thrown = thrown;
            GoDown(0.08f, thrown == Vector3.zero ? 0f : 0.2f);
        }

        /// <summary>Time passes for one who lies there, dead or not.</summary>
        public void Lie(PersonHealth health, float dt)
        {
            Slide(dt);
            if (health.Dead)
            {
                HitTheGround(dt);
                return;
            }

            _body.Animator.enabled = true;
            switch (health.Lie(dt))
            {
                case Rising.GetsUp:
                    _body.Play("Rise", 0.35f);
                    break;
                case Rising.Stands:
                    _body.Takes(true);
                    _body.Play("Locomotion", 0.25f);
                    break;
            }
        }

        static void Bleed(Vector3 at, Vector3 way, float much)
        {
            if (GameSettings.Gore) Gore.Spray(at, way, much);
        }

        void Die(float fade, float from)
        {
            GoDown(fade, from);
            _body.MovedUnseen(true);
        }

        void GoDown(float fade, float from)
        {
            _body.Takes(false);
            _body.PlayNow("Death", fade, from);
        }

        void Slide(float dt)
        {
            if (_thrown.sqrMagnitude < 0.05f) return;
            _legs.Step(_thrown * dt);
            _thrown = Vector3.MoveTowards(_thrown, Vector3.zero, SlowsDown * dt);
        }

        void HitTheGround(float dt)
        {
            if (_fallen <= 0f) return;
            _fallen -= dt;
            if (_fallen > 0f) return;
            EffectSounds.Play("Body_Fall", _he.position, 0.9f, 3f);
            if (!GameSettings.Gore) return;
            for (int i = 0; i < 3; i++) Gore.Stain(_he.position + Vector3.up + Random.insideUnitSphere * 0.4f, 0.9f);
        }

        void Behead(Vector3 way)
        {
            Gore.Behead(_body.Animator, way);
            Transform neck = _body.Animator.GetBoneTransform(HumanBodyBones.Neck);
            Gore.Spray(neck ? neck.position : Chest, Vector3.up * 2f + way, 1f, neck);
        }
    }
}
