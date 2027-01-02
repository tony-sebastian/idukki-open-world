using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Gives a person's clothes Unity's Cloth, and says for every point how far it may leave the place the skeleton puts it:
    /// nothing where the cloth is held, a few centimetres where it hangs free. The clothes themselves come from
    /// Tools/blender/garments.py; this only lets them move. Only the player gets it: cloth costs processor time for every wearer.
    /// </summary>
    public static partial class ClothFactory
    {
        /// <summary>How far a point of a part may move, by where it is on the standing man (his own space: y up from his soles, x across him).</summary>
        delegate float Free(Vector3 at);

        // How far the hem of a mundu to the ankle may go: the calf of the leg behind pushes it so far out.
        const float LetDown = 0.12f;

        /// <summary>
        /// What the cloth lies on: a thigh and a calf on each side, a little thicker than the leg. Unity's Cloth stops at nothing else (P-0070). They touch
        /// nothing but the cloth.
        /// </summary>
        static CapsuleCollider[] Legs(System.Func<string, Transform> bone, float thigh, float calf)
        {
            CapsuleCollider Along(string from, string to, float radius)
            {
                Vector3 a = bone(from).position;
                Vector3 b = bone(to).position;
                var go = new GameObject("Leg for the cloth") { layer = LayerMask.NameToLayer("Ignore Raycast") };
                go.transform.SetParent(bone(from), true);
                go.transform.SetPositionAndRotation((a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, b - a));
                var leg = go.AddComponent<CapsuleCollider>();
                leg.isTrigger = true;
                leg.radius = radius;
                leg.height = Vector3.Distance(a, b) + radius;
                return leg;
            }

            return new[]
            {
                Along("LeftUpLeg", "LeftLeg", 0.080f * thigh),
                Along("RightUpLeg", "RightLeg", 0.080f * thigh),
                Along("LeftLeg", "LeftFoot", 0.062f * calf),
                Along("RightLeg", "RightFoot", 0.062f * calf),
            };
        }

        /// <summary>
        /// And from leg to leg, at the knee, in the middle of the calf and at the ankle: between them the front and the back of the mundu would meet at every
        /// long step, and the far
        /// one come through the near one.
        /// </summary>
        static ClothSphereColliderPair[] BetweenTheLegs(System.Func<string, Transform> bone, float calf)
        {
            SphereCollider At(string side, float down, float radius)
            {
                Transform knee = bone(side + "Leg");
                var go = new GameObject("Leg for the cloth") { layer = LayerMask.NameToLayer("Ignore Raycast") };
                go.transform.SetParent(knee, true);
                go.transform.position = Vector3.Lerp(knee.position, bone(side + "Foot").position, down);
                var ball = go.AddComponent<SphereCollider>();
                ball.isTrigger = true;
                ball.radius = radius;
                return ball;
            }

            ClothSphereColliderPair Across(float down, float radius) =>
                new ClothSphereColliderPair(At("Left", down, radius), At("Right", down, radius));
            return new[] { Across(0f, 0.060f * calf), Across(0.5f, 0.055f * calf), Across(0.95f, 0.045f * calf) };
        }

        public static void Dress(GameObject person) => new Dressing(person).Run();
    }
}
