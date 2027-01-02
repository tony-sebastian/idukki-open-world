using Idukki.Rules.Dress;

namespace Idukki.People
{
    /// <summary>The player in his own clothes: the keys he presses for them, and what he is at. Whoever has none of this beside his clothes is somebody of the
    /// village.</summary>
    public interface IWearer
    {
        DressKeys Keys { get; }
        OnFootNow Now { get; }
        bool Running { get; }

        /// <summary>He sits in a vehicle.</summary>
        bool Sits { get; }

        /// <summary>He sits on a motorcycle.</summary>
        bool Astride { get; }

        /// <summary>How freely he can run in what he wears, 0 to 1.</summary>
        void Runs(float freely);
    }
}
