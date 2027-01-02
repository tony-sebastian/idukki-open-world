using OpenWorld.Rules.People;
using UnityEngine;

namespace OpenWorld.People
{
    public sealed partial class Person
    {
        void Live(float dt)
        {
            Gait.Goes = false;
            Attending = ThePlayer.ComesUpTo(transform.position, _noticesWithin, out Vector3 toPlayer) && !Busy;
            _umbrella.Step(dt, Now().HandsAreFree, _voice);
            _body.Looks(Now().Mood());
            if (_wounds.Reels(Health, dt))
            {
                return;
            }

            _lookOut.Look(_child, dt);
            PersonNow now = Now();
            if (KeepAtIt(now.HasTime, dt))
            {
                return;
            }

            if (now.Pressed)
            {
                Attending = false;
            }

            float speed = Do(now.Which(), toPlayer, dt);
            _moving = Mathf.Lerp(_moving, speed, 1f - Mathf.Exp(-8f * dt));
            (float clip, float rate) = Gait.Legs(_moving, _walkClipSpeed);
            _body.Walk(clip, rate);
            Gait.Goes = !now.Fights;
        }

        PersonNow Now()
        {
            return new PersonNow
            {
                Jumping = _lookOut.Jumping,
                Fights = Fights,
                Afraid = Afraid,
                HasAnErrand = Ways.HasAnErrand,
                Attending = Attending,
                WalksABeat = _walks,
                Sits = Pastime.Sits,
                OnABench = OnABench,
                Busy = Busy,
                Reels = Health.Reeling > 0f,
                Speaks = _body.Speaks,
            };
        }

        // Returns how fast he goes by it.
        float Do(Turn turn, Vector3 toPlayer, float dt)
        {
            switch (turn)
            {
                case Turn.JumpAside:
                    return _lookOut.Step(_child, dt);
                case Turn.Fight:
                    return _harm.Fight(dt);
                case Turn.RunAway:
                    return RunAway(dt);
                case Turn.Errand:
                    return Ways.Errand(dt);
                case Turn.Attend:
                    Face(toPlayer, dt);
                    return 0f;
                case Turn.WalkBeat:
                    return Ways.Beat(_beatEnd, _pace, dt);
                default:
                    return 0f;
            }
        }

        float RunAway(float dt)
        {
            float speed = Ways.RunFrom(_harm.AwayFrom, dt);
            if (Health.CalmsDown(dt))
            {
                Ways.BeginHere();
            }

            return speed;
        }

        // Keeps at what he passes the time with, and drops it when it cannot be done now. Returns whether he is at it: then he neither turns nor walks.
        bool KeepAtIt(bool free, float dt)
        {
            if (_habit == Habit.None)
            {
                return false;
            }

            if (Pastime.Step(free, dt))
            {
                GetUpFromTheBench();
                return false;
            }

            if (!Pastime.AtIt)
            {
                return false;
            }

            _body.Walk(0f, 1f);
            _moving = 0f;
            return true;
        }

        void GetUpFromTheBench()
        {
            SetHabit(Habit.None);
            _body.Feel(true);
            _legs.Step(transform.forward * 0.45f);
            Ways.BeginHere();
        }
    }
}
