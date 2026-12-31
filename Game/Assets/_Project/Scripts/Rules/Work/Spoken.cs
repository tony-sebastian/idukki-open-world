namespace Idukki.Rules.Work
{
    /// <summary>Something said: the words as they are spoken here, and what they mean.</summary>
    public readonly struct Spoken
    {
        public readonly string Said;
        public readonly string Means;

        public Spoken(string said, string means)
        {
            Said = said;
            Means = means;
        }
    }
}
