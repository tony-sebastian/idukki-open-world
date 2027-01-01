namespace Idukki.Rules.Home
{
    /// <summary>A line told to the player at the top of the screen, which goes away by itself after a few seconds.</summary>
    public sealed class Notice
    {
        /// <summary>How long a line stays, in seconds.</summary>
        public const float ShownFor = 4f;

        float _left;

        /// <summary>The line; empty when there is none.</summary>
        public string Words { get; private set; } = "";

        /// <summary>Tells him something; it takes the place of whatever was there.</summary>
        public void Say(string words, float seconds = ShownFor)
        {
            Words = words;
            _left = seconds;
        }

        /// <summary>One step of time, in seconds.</summary>
        public void Step(float dt)
        {
            if (Words.Length == 0)
            {
                return;
            }

            _left -= dt;
            if (_left < 0f)
            {
                Words = "";
            }
        }
    }
}
