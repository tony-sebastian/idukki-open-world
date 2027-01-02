using OpenWorld.Rules.People;
using OpenWorld.World;
using UnityEngine;

namespace OpenWorld.People
{
    /// <summary>Tells the rule of his umbrella (Rules/People/UmbrellaHabit) what is over him, and shows what it answers. Those who stand under a roof for their
    /// work have none.</summary>
    sealed class PersonUmbrella
    {
        const float LooksUpEvery = 0.4f;
        const float OverHisHead = 1.9f;

        readonly Person _he;
        UmbrellaHabit _habit;
        Umbrella _it;
        float _looks;
        bool _roof;

        public PersonUmbrella(Person he) => _he = he;

        bool IsOutside => _he.Is is Person.Role.Bystander or Person.Role.AutoDriver;

        public void Step(float dt, bool handsAreFree, int voice)
        {
            _habit ??= new UmbrellaHabit(voice);
            if (!Weather.Instance || !IsOutside || !_habit.HasOne)
            {
                return;
            }

            float rain = Weather.Instance.Raining;
            LookUp(dt, rain);
            UmbrellaIs now = _habit.Step(
                dt,
                new UmbrellaNow
                {
                    Rain = rain,
                    UnderARoof = _roof,
                    InAVehicle = _he.Seated,
                    HandsAreFree = handsAreFree,
                }
            );
            if (now != UmbrellaIs.Away && !_it)
            {
                _it = _he.gameObject.AddComponent<Umbrella>();
            }

            if (_it)
            {
                _it.Be(now);
            }
        }

        void LookUp(float dt, float rain)
        {
            _looks -= dt;
            if (rain <= 0f || _he.Seated || _looks > 0f)
            {
                return;
            }

            _looks = LooksUpEvery;
            _roof = RoofsAround.IsOver(_he.transform.position + Vector3.up * (OverHisHead * _he.transform.localScale.y));
        }
    }
}
