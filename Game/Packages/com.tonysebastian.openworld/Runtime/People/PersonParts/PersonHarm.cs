using OpenWorld.Core;
using OpenWorld.Rules.People;
using UnityEngine;

namespace OpenWorld.People
{
    /// <summary>
    /// What is done to him and how he answers: he is cut, beaten, run into or frightened, and he falls, dies, runs or hits back. What comes of it is the rule's
    /// (Rules/People/PersonHealth, Strike); a child is never harmed.
    /// </summary>
    sealed class PersonHarm
    {
        const float CutIsSeenWithin = 30f;
        const float BlowIsSeenWithin = 14f;
        const float AccidentIsSeenWithin = 25f;
        const float ThrownBy = 0.45f;

        readonly Person _he;
        readonly PersonBody _body;
        readonly PersonLegs _legs;
        readonly PersonWounds _wounds;
        readonly PersonLookOut _lookOut;
        Fighter _fighter;
        BodyShape _shape;

        public PersonHarm(Person he, PersonBody body, PersonLegs legs, PersonWounds wounds, PersonLookOut lookOut)
        {
            _he = he;
            _body = body;
            _legs = legs;
            _wounds = wounds;
            _lookOut = lookOut;
        }

        /// <summary>What he runs from.</summary>
        public Vector3 AwayFrom { get; private set; }

        public bool Fights => _fighter && _fighter.Active;

        /// <summary>His body in its parts; none for one without a human's bones.</summary>
        public BodyShape Shape => _body.Animator.isHuman ? _shape ??= new BodyShape(_body.Animator) : null;

        PersonHealth Health => _he.Health;

        public float Fight(float dt) => _fighter.Step(dt);

        public void Chase(bool on)
        {
            if (on)
            {
                _fighter = Fighter.Begin(_he, true, true);
            }
            else if (_fighter)
            {
                _fighter.End();
            }
        }

        /// <summary>He is cut. Returns whether it killed him.</summary>
        public bool Cut(Wound wound)
        {
            Harm harm = Health.Cut(wound.Part, wound.Speed, wound.Beheads, _he.Brave);
            if (harm == Harm.None)
            {
                return Health.Dead;
            }

            AwayFrom = wound.From.ToEngine();
            CameFrom side = Side(AwayFrom - _he.transform.position);
            GoesAbout();
            FrightenOthers(CutIsSeenWithin, AwayFrom);
            if (harm == Harm.Dies)
            {
                _he.IsGone();
                _wounds.DieOfACut(wound, ShownHarm.Dies(wound.Part, side));
                return true;
            }

            _wounds.Cut(wound.At.ToEngine(), wound.Way.ToEngine());
            if (harm == Harm.Falls)
            {
                Fall(ShownHarm.Falls(wound.Part, side));
                return false;
            }

            _wounds.Reel(Health, ShownHarm.Staggers(wound.Part, side, !_he.IsWoman));
            HitsBack(true);
            return false;
        }

        /// <summary>He is hit with a fist or a stick. Returns whether he fell.</summary>
        public bool Beat(Vector3 from, BodyPart part, float force, bool takesAStick)
        {
            if (_he.Seated)
            {
                return false;
            }

            Harm harm = Health.Beat(part, force, _he.Brave);
            if (harm == Harm.None)
            {
                return false;
            }

            AwayFrom = from;
            CameFrom side = Side(from - _he.transform.position);
            _wounds.Cry(1.5f, 0.8f, 4f);
            FrightenOthers(BlowIsSeenWithin, from);
            if (harm == Harm.Falls)
            {
                Fall(ShownHarm.Falls(part, side));
                return true;
            }

            _wounds.Reel(Health, ShownHarm.Staggers(part, side, false));
            HitsBack(takesAStick);
            return false;
        }

        /// <summary>A vehicle has run into him. A child is never touched: it is out of the way.</summary>
        /// <param name="straightAtHim">How much of its speed goes straight at him, in metres a second.</param>
        public void RunInto(Vector3 velocity, float straightAtHim, BodyPart highest)
        {
            if (_he.Seated)
            {
                return;
            }

            velocity.y = 0f;
            Harm harm = Health.RunInto(straightAtHim, highest);
            if (harm == Harm.StepsAside)
            {
                _lookOut.Jump(Vector3.Cross(Vector3.up, velocity.normalized));
            }

            if (harm != Harm.Falls && harm != Harm.Dies)
            {
                return;
            }

            CameFrom side = Side(-velocity);
            GoesAbout();
            _wounds.Cry(1f, 1f, 5f);
            FrightenOthers(AccidentIsSeenWithin, _he.transform.position);
            if (harm == Harm.Falls)
            {
                EndTheFight();
                _wounds.Fall(velocity * ThrownBy, ShownHarm.ByAVehicle(side, straightAtHim, false));
                return;
            }

            _he.IsGone();
            _wounds.DieOfAVehicle(velocity, ShownHarm.ByAVehicle(side, straightAtHim, true));
        }

        /// <summary>He has seen something terrible and runs from it.</summary>
        public void Frighten(Vector3 from)
        {
            if (Health.Frighten(Fights))
            {
                AwayFrom = from;
            }
        }

        void HitsBack(bool withAStick)
        {
            if (_he.Brave)
            {
                _fighter = Fighter.Begin(_he, withAStick, _he.Is == Person.Role.Police);
            }
        }

        void Fall(Taken how)
        {
            EndTheFight();
            _wounds.Fall(how);
        }

        void EndTheFight()
        {
            if (_fighter)
            {
                _fighter.End();
            }
        }

        CameFrom Side(Vector3 towards)
        {
            towards.y = 0f;
            return ShownHarm.Side(Vector3.SignedAngle(_he.transform.forward, towards, Vector3.up));
        }

        // A bad leg or arm is seen from now on, whatever he does.
        void GoesAbout()
        {
            _body.GoesAbout(Health.Goes);
            _legs.AtMost = ShownHarm.FastestWhen(Health.Goes);
        }

        void FrightenOthers(float within, Vector3 from)
        {
            Vector3 here = _he.transform.position;
            foreach (Person other in Person.Within(here, within))
            {
                if (other != _he)
                {
                    other.Frighten(from);
                }
            }
        }
    }
}
