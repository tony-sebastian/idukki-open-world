using Idukki.Rules.People;

namespace Idukki.Rules.Body
{
    /// <summary>
    /// What is seen of the player's own hurts, by the same movements as everybody's (People/ShownHarm): he takes a blow by where it met him,
    /// goes down when he can bear no more, and limps while he is badly hurt, though not when he runs for his life: it costs him no pace.
    /// </summary>
    public sealed class SeenHurt
    {
        /// <summary>Below this share of his health he limps.</summary>
        public const float LimpsBelow = 0.3f;

        const float ShownFor = 0.55f;

        string _blow;
        CameFrom _side;
        BodyPart _part = BodyPart.Chest;
        float _left;

        public void Struck(BodyPart part, CameFrom side)
        {
            _part = part;
            _side = side;
            _blow = ShownHarm.Staggers(part, side, false).ToString();
            _left = ShownFor;
        }

        /// <summary>The movement for it now; none when there is nothing to be seen.</summary>
        public string Step(float seconds, bool down)
        {
            _left -= seconds;
            if (down)
            {
                return ShownHarm.Falls(_part, _side).ToString();
            }

            return _left > 0f ? _blow : null;
        }

        /// <summary>How he stands and walks: limping, or, with none, as always.</summary>
        public static string Walks(float healthLeft, bool runs) => healthLeft < LimpsBelow && !runs ? nameof(Goes.Limps) : null;
    }
}
