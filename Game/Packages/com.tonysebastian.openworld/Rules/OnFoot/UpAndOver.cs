using System.Numerics;

namespace OpenWorld.Rules.OnFoot
{
    /// <summary>One climb, from where he stood over the top to where he ends up.</summary>
    public sealed class UpAndOver
    {
        readonly Vector3 _from;
        readonly Vector3 _top;
        readonly Vector3 _to;
        float _time;

        public UpAndOver(Vector3 from, Vector3 top, Vector3 to, float height)
        {
            _from = from;
            _top = top;
            _to = to;
            Height = height;
            Seconds = ClimbOver.Seconds(height);
        }

        /// <summary>How high the thing is, in metres.</summary>
        public float Height { get; }

        /// <summary>How long it takes.</summary>
        public float Seconds { get; }

        public bool Done => _time >= Seconds;

        /// <summary>Where he is a moment later.</summary>
        public Vector3 Step(float dt)
        {
            _time += dt;
            return ClimbOver.Where(_from, _top, _to, Maths.Clamp(_time / Seconds, 0f, 1f));
        }
    }
}
