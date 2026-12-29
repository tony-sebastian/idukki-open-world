namespace Idukki.Core
{
    /// <summary>Carries directions and speeds between the engine's vectors and the plain ones the rules use. Same axes, same metres.</summary>
    public static class RuleVectors
    {
        /// <summary>The engine's vector as the rules see it.</summary>
        public static System.Numerics.Vector3 ToRule(this UnityEngine.Vector3 vector)
        {
            return new System.Numerics.Vector3(vector.x, vector.y, vector.z);
        }

        /// <summary>A rule's vector as the engine sees it.</summary>
        public static UnityEngine.Vector3 ToEngine(this System.Numerics.Vector3 vector)
        {
            return new UnityEngine.Vector3(vector.X, vector.Y, vector.Z);
        }
    }
}
