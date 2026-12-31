namespace Idukki.Rules.Home
{
    /// <summary>The last place where all was well with him. After a knock-out he is put there again.</summary>
    public sealed class SafeGround
    {
        const float LooksEvery = 1f;
        const float Upright = 0.9f;
        const float Wades = 0.5f;

        float _wait;

        /// <summary>At the wheel: all wheels on the ground, and the vehicle upright.</summary>
        public static bool AtTheWheel(bool allWheelsDown, float upright) => allWheelsDown && upright > Upright;

        /// <summary>On foot: on the ground, and not in deep water.</summary>
        public static bool OnFoot(bool grounded, float waterDepth) => grounded && waterDepth < Wades;

        /// <summary>Whether this place is to be remembered now. Asked at every step.</summary>
        public bool Remembers(bool safe, bool knockedOut, float seconds)
        {
            _wait -= seconds;
            if (_wait > 0f || !safe || knockedOut)
            {
                return false;
            }

            Remembered();
            return true;
        }

        /// <summary>A place was remembered for another reason: he got out there.</summary>
        public void Remembered() => _wait = LooksEvery;
    }
}
