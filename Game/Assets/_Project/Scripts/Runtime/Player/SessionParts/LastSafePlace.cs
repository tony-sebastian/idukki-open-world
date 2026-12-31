using Idukki.Rules.Home;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>The last place that was safe: he is put back there after a knock-out. What counts as safe, and how often it is noted, is the rule's
    /// (SafeGround).</summary>
    sealed class LastSafePlace
    {
        readonly SafeGround _rule = new SafeGround();

        public bool Known { get; private set; }

        public Vector3 Position { get; private set; }

        public float Heading { get; private set; }

        public void Step(bool safe, bool down, Transform where, float dt)
        {
            if (_rule.Remembers(safe, down, dt))
            {
                Remember(where.position, where.eulerAngles.y);
            }
        }

        public void Remember(Vector3 position, float heading)
        {
            _rule.Remembered();
            Position = position;
            Heading = heading;
            Known = true;
        }
    }
}
