using System.Numerics;

namespace OpenWorld.Rules.OnFoot
{
    /// <summary>
    /// He walks to a place by himself, as out of his door in the morning. Whatever the player does with him gives him back at once; so does arriving, and so
    /// does something in the way that he does not get past.
    /// </summary>
    public sealed class ByHimself
    {
        /// <summary>As a share of his walking pace: he is in no hurry.</summary>
        public const float Pace = 0.75f;

        const float Arrived = 0.2f;
        const float GivesUpAfter = 8f;

        Vector3? _place;
        float _for;

        public bool Goes => _place.HasValue;

        public void To(Vector3 place)
        {
            _place = place;
            _for = GivesUpAfter;
        }

        public void Stops() => _place = null;

        /// <summary>The way he goes, along the ground and as long as his pace; none when he is the player's again.</summary>
        /// <param name="taken">The player pushes him, or has him jump.</param>
        public Vector3? Way(Vector3 from, bool taken, float seconds)
        {
            if (_place == null)
            {
                return null;
            }

            Vector3 to = _place.Value - from;
            to.Y = 0f;
            _for -= seconds;
            if (!taken && to.Length() >= Arrived && _for > 0f)
            {
                return Vector3.Normalize(to) * Pace;
            }

            Stops();
            return null;
        }
    }
}
