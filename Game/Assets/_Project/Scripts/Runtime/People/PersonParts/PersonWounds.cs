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
        const float SlowsDown = 11f; // metres a second, every second, over the ground
        const float HitsTheGroundAfter = 1.35f;
        const float EasesFor = 0.45f;
        const string AHeadless = "Death";

        readonly Transform _he;
        readonly PersonBody _body;
        readonly PersonLegs _legs;
        readonly string _cry;
        readonly EasedPose _eased;
        Vector3 _thrown;
        Taken _fell = Taken.FallBack;
        float _fallen;

        public PersonWounds(Transform he, PersonBody body, PersonLegs legs, bool woman)
        {
            _he = he;
            _body = body;
            _legs = legs;
            _eased = new EasedPose(body.Animator);
            _cry = woman ? "Hurt_Woman" : "Hurt_Man";
        }

        Vector3 Chest => _he.position + Vector3.up * 1.25f;

        public void Cry(float height, float loud, float near) => EffectSounds.Play(_cry, _he.position + Vector3.up * height, loud, near);

        /// <summary>He staggers, until he stands steady again. Returns whether he still did.</summary>
        public bool Reels(PersonHealth health, float dt)
        {
            if (health.Reeling <= 0f)
            {
                return false;
            }

            _body.Animator.speed = 1f;
            if (health.Steadies(dt))
            {
                _body.Stand(0.25f);
            }

            return true;
        }

        public void Reel(PersonHealth health, Taken how)
        {
            health.HeldFor(ShownHarm.Holds(how));
            _body.PlayNow(how.ToString(), 0.06f);
        }

        /// <summary>Cut, and alive.</summary>
        public void Cut(Vector3 at, Vector3 way)
        {
            Bleed(at, way, 0.45f);
            Cry(1.25f, 1f, 5f);
        }

        public void DieOfACut(Wound wound, Taken how)
        {
            bool headless = wound.Beheads && GameSettings.Gore;
            Vector3 way = wound.Way.ToEngine();
            Die(headless ? AHeadless : how.ToString(), 0.1f);
            _fallen = headless ? HitsTheGroundAfter : ShownHarm.MeetsTheGroundAfter(how);
            if (headless)
            {
                Behead(way);
                return;
            }

            Bleed(wound.At.ToEngine(), way, 0.9f);
            Cry(1.25f, 1f, 5f);
        }

        public void DieOfAVehicle(Vector3 velocity, Taken how)
        {
            _thrown = velocity * 0.6f;
            FaceIt(velocity, how == Taken.DieThrown);
            Die(how.ToString(), 0.05f);
            _fallen = ShownHarm.MeetsTheGroundAfter(how);
        }

        /// <summary>He goes down where he stands and will get up again.</summary>
        public void Fall(Taken how)
        {
            _fell = how;
            _thrown = Vector3.zero;
            GoDown(how.ToString(), 0.08f);
        }

        /// <summary>He is thrown down and will get up again.</summary>
        public void Fall(Vector3 thrown, Taken how)
        {
            FaceIt(thrown, how is Taken.Thrown or Taken.FallLeg);
            Fall(how);
            _thrown = thrown;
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
            Taken rises = ShownHarm.Rises(_fell);
            switch (health.Lie(dt, ShownHarm.Holds(rises)))
            {
                case Rising.GetsUp:
                    _eased.Keep(EasesFor);
                    LieAsHeLies(rises == Taken.RiseFront);
                    _body.PlayNow(rises.ToString(), 0f);
                    break;
                case Rising.Stands:
                    _body.Takes(true);
                    _body.Stand(0.3f);
                    break;
            }
        }

        /// <summary>After his body has been moved for this picture: he goes over from how he lay, or stood, and does not jump.</summary>
        public void Ease(float dt) => _eased.Step(dt);

        // A vehicle turns him to it, or away from it: thrown back he flies on his back, from behind he falls on his face.
        void FaceIt(Vector3 velocity, bool towardsIt)
        {
            velocity.y = 0f;
            if (velocity.sqrMagnitude < 0.01f)
            {
                return;
            }

            _eased.Keep(0.15f);
            _he.rotation = Quaternion.LookRotation(towardsIt ? -velocity : velocity);
        }

        // The fall left him lying some way round; getting up begins with his feet before him, or behind him when he lies on his face.
        void LieAsHeLies(bool onHisFace)
        {
            Transform hips = _body.Animator.GetBoneTransform(HumanBodyBones.Hips);
            Transform head = _body.Animator.GetBoneTransform(HumanBodyBones.Head);
            Vector3 up = head.position - hips.position;
            up.y = 0f;
            if (up.sqrMagnitude > 0.01f)
            {
                _he.rotation = Quaternion.LookRotation(onHisFace ? up : -up);
            }
        }

        static void Bleed(Vector3 at, Vector3 way, float much)
        {
            if (GameSettings.Gore)
            {
                Gore.Spray(at, way, much);
            }
        }

        void Die(string how, float fade)
        {
            GoDown(how, fade);
            _body.MovedUnseen(true);
        }

        void GoDown(string how, float fade)
        {
            _body.Takes(false);
            _body.PlayNow(how, fade);
        }

        void Slide(float dt)
        {
            if (_thrown.sqrMagnitude < 0.05f)
            {
                return;
            }

            _legs.Step(_thrown * dt);
            _thrown = Vector3.MoveTowards(_thrown, Vector3.zero, SlowsDown * dt);
        }

        void HitTheGround(float dt)
        {
            if (_fallen <= 0f)
            {
                return;
            }

            _fallen -= dt;
            if (_fallen > 0f)
            {
                return;
            }

            EffectSounds.Play("Body_Fall", _he.position, 0.9f, 3f);
            if (!GameSettings.Gore)
            {
                return;
            }

            for (int i = 0; i < 3; i++)
            {
                Gore.Stain(_he.position + Vector3.up + Random.insideUnitSphere * 0.4f, 0.9f);
            }
        }

        void Behead(Vector3 way)
        {
            Gore.Behead(_body.Animator, way);
            Transform neck = _body.Animator.GetBoneTransform(HumanBodyBones.Neck);
            Gore.Spray(neck ? neck.position : Chest, Vector3.up * 2f + way, 1f, neck);
        }
    }
}
