namespace Idukki.Rules.Dress
{
    /// <summary>
    /// The skin under his clothes is left out. If a garment should ever not come onto the picture, he would be seen without a chest (the owner's phone,
    /// 2027-01-02, P-0134). So it is watched: when his body is seen and a garment that he wears is not, his skin is drawn whole until it is.
    /// </summary>
    public sealed class NeverHalf
    {
        /// <summary>So long it may be missing, in seconds: one that is just being put on comes a picture late.</summary>
        public const float After = 0.15f;

        float _missing;

        /// <summary>A moment more. Whether his skin is to be drawn whole.</summary>
        public bool Step(bool bodySeen, bool clothesSeen, float dt)
        {
            _missing = bodySeen && !clothesSeen ? _missing + dt : 0f;
            return _missing > After;
        }
    }
}
