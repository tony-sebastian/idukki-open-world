using Idukki.Rules.People;
using Idukki.World;

namespace Idukki.People
{
    /// <summary>Puts his umbrella up in the rain and down again (Rules/People/Attention). Those who stand under a roof for their work have none.</summary>
    sealed class PersonUmbrella
    {
        readonly Person _he;
        Umbrella _it;

        public PersonUmbrella(Person he) => _he = he;

        bool IsOutside => _he.Is is Person.Role.Bystander or Person.Role.AutoDriver;

        public void Step(bool handsAreFree, int voice)
        {
            bool wants =
                Weather.Instance && Attention.TakesAnUmbrella(Weather.Instance.Raining, IsOutside && handsAreFree, _he.IsChild, voice);
            if (wants && !_it)
            {
                _it = _he.gameObject.AddComponent<Umbrella>();
            }

            if (_it)
            {
                _it.Want(wants);
            }
        }
    }
}
