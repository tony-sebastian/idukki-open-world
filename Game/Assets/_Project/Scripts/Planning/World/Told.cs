using System;

namespace Idukki.Planning
{
    /// <summary>What the planning has to say of itself, for the log of an import. Who runs it decides where that goes; in a quick test nowhere.</summary>
    public static class Told
    {
        public static Action<string> To { get; set; }

        public static void Say(string words) => To?.Invoke(words);
    }
}
