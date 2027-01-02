namespace OpenWorld.Core
{
    /// <summary>Carries directions and speeds between the engine's vectors and the plain ones the rules use. Same axes, same metres.</summary>
    public static class RuleVectors
    {
        /// <summary>The engine's vector as the rules see it.</summary>
        public static System.Numerics.Vector3 ToRule(this UnityEngine.Vector3 vector)
        {
            return new System.Numerics.Vector3(vector.x, vector.y, vector.z);
        }

        public static System.Numerics.Vector2 ToRule(this UnityEngine.Vector2 vector)
        {
            return new System.Numerics.Vector2(vector.x, vector.y);
        }

        public static UnityEngine.Vector2 ToEngine(this System.Numerics.Vector2 vector)
        {
            return new UnityEngine.Vector2(vector.X, vector.Y);
        }

        /// <summary>A colour as the rules see it: red, green and blue.</summary>
        public static System.Numerics.Vector3 ToRule(this UnityEngine.Color colour)
        {
            return new System.Numerics.Vector3(colour.r, colour.g, colour.b);
        }

        /// <summary>A rule's colour as the engine sees it.</summary>
        public static UnityEngine.Color ToColour(this System.Numerics.Vector3 colour)
        {
            return new UnityEngine.Color(colour.X, colour.Y, colour.Z, 1f);
        }

        /// <summary>A rule's four numbers as the engine sees them.</summary>
        public static UnityEngine.Vector4 ToEngine(this System.Numerics.Vector4 four)
        {
            return new UnityEngine.Vector4(four.X, four.Y, four.Z, four.W);
        }

        /// <summary>A rule's vector as the engine sees it.</summary>
        public static UnityEngine.Vector3 ToEngine(this System.Numerics.Vector3 vector)
        {
            return new UnityEngine.Vector3(vector.X, vector.Y, vector.Z);
        }
    }
}
