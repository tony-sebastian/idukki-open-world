using Idukki.Player;
using Idukki.Rules.Dress;
using UnityEngine;

namespace Idukki.People
{
    /// <summary>
    /// A man of the village and his kaili: now and then he stops, folds it up and walks on, and some let it down as the player passes. When he
    /// does so is a rule (<see cref="MunduHabit"/>); this tells the rule what is round him and shows what it answers.
    /// </summary>
    [RequireComponent(typeof(Mundu))]
    public sealed class VillageMundu : MonoBehaviour
    {
        const float SeenWithin = 34f; // further off nobody sees his hands, and he is not moved every frame: it is done at once
        const float InFront = 0.3f; // the player is before him, not beside or behind

        Person _person;
        Mundu _mundu;
        MunduHabit _habit;

        /// <summary>What he has done with it so far today.</summary>
        public MunduHabit Habit => _habit;

        void Awake()
        {
            _person = GetComponent<Person>();
            _mundu = GetComponent<Mundu>();
            Vector3 home = transform.position;
            _habit = new MunduHabit(Mathf.RoundToInt(home.x * 7f + home.z * 13f), _mundu.Folded);
        }

        bool HandsFree =>
            !(
                _person.Busy
                || _person.Dead
                || _person.Down
                || _person.Afraid
                || _person.Fights
                || _person.Seated
                || _person.Does != Person.Habit.None
            );

        void Update()
        {
            PlayerSession player = PlayerSession.Instance;
            if (!player)
            {
                return;
            }

            Vector3 to = player.transform.position - transform.position;
            float metres = to.magnitude;
            bool free = HandsFree;
            MunduWish wish = _habit.Step(Time.deltaTime, free, metres, Vector3.Dot(to.normalized, transform.forward) > InFront);
            if (wish != MunduWish.Nothing)
            {
                Do(wish == MunduWish.FoldUp, metres < SeenWithin && _person.Shown);
            }

            _mundu.Pass(Time.deltaTime, free);
        }

        void Do(bool fold, bool seen)
        {
            if (!seen)
            {
                _mundu.Wear(fold);
                return;
            }

            _person.StandStill(fold ? Folding.UpSeconds : Folding.DownSeconds);
            _mundu.BeginToFold(fold);
        }
    }
}
