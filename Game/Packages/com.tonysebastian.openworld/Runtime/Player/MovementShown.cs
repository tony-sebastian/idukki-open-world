using UnityEngine;

namespace OpenWorld.Player
{
    /// <summary>
    /// How much of a movement his animator is showing at this moment, from 0 (not at all) to 1 (that movement alone). While one
    /// movement comes in over another it is the share the cross-fade has reached. It reads the engine and decides nothing about
    /// the game: the rules are given the number (see <see cref="OpenWorld.Rules.Water.HeadFirst"/>, which turns him for the dive's pose
    /// only as far as that pose is shown).
    /// </summary>
    public static class MovementShown
    {
        /// <summary>The share of <paramref name="movement"/> (the hash of its state's name) shown on the first layer.</summary>
        public static float Share(Animator animator, int movement)
        {
            bool now = animator.GetCurrentAnimatorStateInfo(0).shortNameHash == movement;
            if (!animator.IsInTransition(0))
            {
                return now ? 1f : 0f;
            }

            float reached = Mathf.Clamp01(animator.GetAnimatorTransitionInfo(0).normalizedTime);
            if (animator.GetNextAnimatorStateInfo(0).shortNameHash == movement)
            {
                return now ? 1f : reached;
            }

            return now ? 1f - reached : 0f;
        }
    }
}
