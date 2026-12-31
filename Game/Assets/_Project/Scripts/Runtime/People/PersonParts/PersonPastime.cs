using Idukki.Rules.People;

namespace Idukki.People
{
    /// <summary>What he passes the time with, shown: he begins, drinks again, lowers it, and drops it when something else calls (the rule: Pastime).</summary>
    sealed class PersonPastime
    {
        const string AsHeStands = "Locomotion";

        readonly PersonBody _body;
        readonly Pastime _rule;
        readonly string _clip;
        readonly bool _sits;
        readonly float _begins;

        public PersonPastime(Person.Habit habit, int voice, PersonBody body)
        {
            bool drinks = habit == Person.Habit.Drink;
            _body = body;
            _rule = new Pastime(drinks, voice);
            _clip = habit.ToString();
            _sits = habit is Person.Habit.Sit or Person.Habit.SitTalk;
            _begins = drinks ? 0f : voice * 0.37f % 1.5f;          // two side by side do not move as one
        }

        public bool Sits => _sits;

        public bool AtIt => _rule.AtIt;

        public bool OnABench => _sits && _rule.AtIt;

        /// <summary>He is free for it, or not. Returns whether he got up from a bench just now: that is the end of it.</summary>
        public bool Step(bool free, float dt)
        {
            switch (_rule.Step(free, dt))
            {
                case PastimeNews.Begins:
                    if (_sits) _body.Feel(false);
                    _body.Play(_clip, _sits ? 0f : 0.35f, _begins);
                    break;
                case PastimeNews.DrinksAgain:
                    _body.Play(_clip, 0.3f);
                    break;
                case PastimeNews.LowersIt:
                    _body.Play(AsHeStands, 0.4f);
                    break;
                case PastimeNews.Drops:
                    _body.Play(AsHeStands, 0.25f);
                    return _sits;
            }

            return false;
        }
    }
}
