using System;
using System.Collections.Generic;
using System.Linq;
using Idukki.People;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Gives a person's clothes Unity's Cloth, and says for every point how far it may leave the place the skeleton puts it:
    /// nothing where the cloth is held, a few centimetres where it hangs free. The clothes themselves come from
    /// Tools/blender/garments.py; this only lets them move. Only the player gets it: cloth costs processor time for every wearer.
    /// </summary>
    public static class ClothFactory
    {
        /// <summary>How far a point of a part may move, by where it is on the standing man (his own space: y up from his soles, x across him).</summary>
        delegate float Free(Vector3 at);

        // How far the hem of a mundu to the ankle may go: the calf of the leg behind pushes it so far out.
        const float LetDown = 0.12f;

        /// <summary>
        /// What the cloth lies on: a thigh and a calf on each side, a little thicker than the leg. Unity's Cloth stops at nothing else (P-0070). They touch
        /// nothing but the cloth.
        /// </summary>
        static CapsuleCollider[] Legs(System.Func<string, Transform> bone)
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
                Along("LeftUpLeg", "LeftLeg", 0.080f),
                Along("RightUpLeg", "RightLeg", 0.080f),
                Along("LeftLeg", "LeftFoot", 0.062f),
                Along("RightLeg", "RightFoot", 0.062f),
            };
        }

        /// <summary>
        /// And from leg to leg, at the knee, in the middle of the calf and at the ankle: between them the front and the back of the mundu would meet at every
        /// long step, and the far
        /// one come through the near one.
        /// </summary>
        static ClothSphereColliderPair[] BetweenTheLegs(System.Func<string, Transform> bone)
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
            return new[] { Across(0f, 0.060f), Across(0.5f, 0.055f), Across(0.95f, 0.045f) };
        }

        public static void Dress(GameObject person)
        {
            Transform Bone(string name) =>
                // bones only: parts of the body have names too
                person.GetComponentsInChildren<Transform>(true).First(b => b.name.EndsWith(":" + name, StringComparison.Ordinal));
            float Y(string bone) => person.transform.InverseTransformPoint(Bone(bone).position).y;
            float X(string bone) => Mathf.Abs(person.transform.InverseTransformPoint(Bone(bone).position).x);
            float hips = Y("Hips");
            float waist = hips + 0.11f;
            float knee = Y("LeftLeg");
            float ankle = Y("LeftFoot");
            float armpit = Y("LeftArm") - 0.08f;
            float neck = Y("Neck");
            float shoulder = X("LeftArm");
            float tail = hips - 0.095f;
            float Ramp(float from, float to, float y) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, y));
            float Sleeve(Vector3 p) =>
                Mathf.Abs(p.x) > shoulder + 0.02f && p.y > armpit - 0.14f
                    ? 0.010f * Ramp(shoulder + 0.02f, shoulder + 0.12f, Mathf.Abs(p.x))
                    : -1f; // -1: not on a sleeve
            var rules = new Dictionary<string, Free>
            {
                // Folded up it is several layers in one place. Moved as cloth each goes its own way and they come through one another in every picture: a
                // flicker (P-0071). So
                // that one follows his legs and is no cloth.
                // let down: held as far as the shirt's tail reaches, or it would come out through it; freest at the hem
                ["MunduDown"] = p => LetDown * Ramp(tail - 0.03f, ankle + 0.05f, p.y),
                // the same, whole, as he wears it without a shirt
                ["MunduBare"] = p => LetDown * Ramp(waist - 0.12f, ankle + 0.05f, p.y),
                // the shirt worn out: held at collar and shoulders, the tail free
                ["Clothes"] = p =>
                    p.y > neck - 0.03f ? 0f
                    : Sleeve(p) >= 0f ? Sleeve(p)
                    : 0.035f * Ramp(armpit - 0.10f, tail, p.y),
                // the shirt tucked in: held at the waist as well, a little play in the fullness above it
                ["ClothesTucked"] = p =>
                    p.y > neck - 0.03f ? 0f
                    : Sleeve(p) >= 0f ? Sleeve(p)
                    : 0.016f * Ramp(armpit - 0.10f, waist + 0.10f, p.y) * Ramp(waist + 0.005f, waist + 0.06f, p.y),
            };
            CapsuleCollider[] legs = Legs(Bone);
            ClothSphereColliderPair[] between = BetweenTheLegs(Bone);
            var made = new List<Cloth>();
            foreach (SkinnedMeshRenderer part in person.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!rules.TryGetValue(part.name, out Free free))
                {
                    continue;
                }

                var cloth = part.gameObject.AddComponent<Cloth>();
                Vector3[] own = part.sharedMesh.vertices;
                ClothSkinningCoefficient[] limits = cloth.coefficients;
                // Cloth counts points that share a place as one, in the order the mesh first names them.
                var seen = new Dictionary<Vector3, int>();
                var places = new List<Vector3>();
                foreach (Vector3 v in own)
                {
                    if (!seen.ContainsKey(v))
                    {
                        seen[v] = places.Count;
                        places.Add(v);
                    }
                }

                if (places.Count != limits.Length)
                {
                    throw new System.InvalidOperationException(
                        $"{part.name}: the cloth has {limits.Length} points and the mesh {places.Count} places; they cannot be matched."
                    );
                }

                Matrix4x4 toPerson = person.transform.worldToLocalMatrix * part.transform.localToWorldMatrix;
                float most = 0f;
                // How far a point may sink in from where the skeleton holds it. A shirt hangs 6 mm off the mundu and the skin under its tail:
                // let in 12 mm like the rest, its tail fell in on the forward hip as he stood and the mundu or the boxer came through it.
                float inward = part.name.StartsWith("Clothes", StringComparison.Ordinal) ? 0.003f : 0.012f;
                for (int i = 0; i < limits.Length; i++)
                {
                    float d = Mathf.Max(0f, free(toPerson.MultiplyPoint3x4(places[i])));
                    limits[i].maxDistance = d;
                    limits[i].collisionSphereDistance = inward;
                    most = Mathf.Max(most, d);
                }
                cloth.coefficients = limits;
                cloth.stretchingStiffness = 1f;
                cloth.bendingStiffness = 0.65f;
                cloth.damping = 0.22f;
                cloth.useGravity = true;
                cloth.friction = 0.3f;
                cloth.worldVelocityScale = 0.6f;
                cloth.worldAccelerationScale = 0.8f;
                cloth.clothSolverFrequency = part.name.StartsWith("Mundu", StringComparison.Ordinal) ? 120f : 90f;
                if (part.name.StartsWith("Mundu", StringComparison.Ordinal))
                {
                    cloth.bendingStiffness = 0.9f;
                }

                cloth.sleepThreshold = 0f;
                cloth.useVirtualParticles = 0f;
                made.Add(cloth);
                if (part.name.StartsWith("Mundu", StringComparison.Ordinal))
                {
                    cloth.capsuleColliders = legs;
                    cloth.sphereColliders = between;
                }

                Debug.Log(
                    $"IDUKKI_CLOTH {part.name}: {limits.Length} points, {limits.Count(l => l.maxDistance > 0.001f)} free, up to {most * 100f:0.0} cm"
                );
            }
            if (made.Count > 0)
            {
                person.AddComponent<ClothInWind>().Configure(made.ToArray());
            }
        }
    }
}
