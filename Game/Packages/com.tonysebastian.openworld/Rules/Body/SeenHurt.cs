using OpenWorld.Rules.People;

namespace OpenWorld.Rules.Body
{
    /// <summary>
    /// What is seen of the player's own hurts, by the same movements as everybody's (People/ShownHarm): he takes a blow by where it met him,
    /// and goes down when he can bear no more. On his feet he always moves as he does unhurt: he limped once, bent and with his arms out, for as long as he
    /// was badly hurt, and the owner took it for the pose of the motorcycle he had just got off (P-0127).
    /// </summary>
    public sealed class SeenHurt
    {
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
    }
}
