namespace Idukki.Editor.World
{
    /// <summary>A stretch of road that passes over a river or stream: samples Start..End of road Run, bank to bank.</summary>
    public sealed class Crossing
    {
        public int Run { get; set; }
        public int Start { get; set; }
        public int End { get; set; }
        public float WaterLevel { get; set; }
        public bool River { get; set; }
    }
}
