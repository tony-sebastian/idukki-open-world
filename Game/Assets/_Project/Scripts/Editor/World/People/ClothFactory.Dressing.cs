using System;
using System.Collections.Generic;
using System.Linq;
using OpenWorld.People;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class ClothFactory
    {
        sealed class Dressing
        {
            readonly GameObject _person;
            float _armpit;
            float _shoulder;
            Dictionary<string, Free> _rules;

            public Dressing(GameObject person)
            {
                _person = person;
            }

            public void Run()
            {
                Measure();
                HangCloth();
            }

            // Everything below is measured on him, so he has to stand as his clothes were made. He was once measured on the seat of the jeep: "above the neck"
            // was then the whole shirt, none of it was free, and Unity drew it behind him (P-0134).
            void MustStand()
            {
                float hips = Y("Hips");
                float legs = Y("LeftUpLeg") - Y("LeftFoot");
                if (hips < 0.5f * Y("Neck") || legs < 0.6f * hips)
                {
                    throw new InvalidOperationException(
                        $"{_person.name} does not stand (hips at {hips:0.00} m): his clothes cannot be measured."
                    );
                }
            }

            void Measure()
            {
                MustStand();
                float hips = Y("Hips");
                float waist = hips + 0.11f;
                float knee = Y("LeftLeg");
                float ankle = Y("LeftFoot");
                _armpit = Y("LeftArm") - 0.08f;
                float neck = Y("Neck");
                _shoulder = X("LeftArm");
                float tail = hips - 0.095f;
                _rules = new Dictionary<string, Free>
                {
                    // Folded up it is several layers in one place. Moved as cloth each goes its own way and they come through one another in every
                    // picture: a flicker (P-0071). So that one follows his legs and is no cloth. let down: held as far as the shirt's tail reaches,
                    // or it would come out through it; freest at the hem
                    ["MunduDown"] = p => LetDown * Ramp(tail - 0.03f, ankle + 0.05f, p.y),
                    // the same, whole, as he wears it without a shirt
                    ["MunduBare"] = p => LetDown * Ramp(waist - 0.12f, ankle + 0.05f, p.y),
                    // the shirt worn out: held at collar and shoulders, the tail free
                    ["Clothes"] = p =>
                        p.y > neck - 0.03f ? 0f
                        : Sleeve(p) >= 0f ? Sleeve(p)
                        : 0.035f * Ramp(_armpit - 0.10f, tail, p.y),
                    // the shirt tucked in: held at the waist as well, a little play in the fullness above it
                    ["ClothesTucked"] = p =>
                        p.y > neck - 0.03f ? 0f
                        : Sleeve(p) >= 0f ? Sleeve(p)
                        : 0.016f * Ramp(_armpit - 0.10f, waist + 0.10f, p.y) * Ramp(waist + 0.005f, waist + 0.06f, p.y),
                };
            }

            void HangCloth()
            {
                BodyBuild.Thickness build = _person.TryGetComponent(out BodyBuild his) ? his.Build : default;
                float thigh = build.thigh > 0f ? build.thigh : 1f;
                float calf = build.calf > 0f ? build.calf : 1f;
                CapsuleCollider[] legs = Legs(Bone, thigh, calf);
                ClothSphereColliderPair[] between = BetweenTheLegs(Bone, calf);
                var made = new List<Cloth>();
                foreach (SkinnedMeshRenderer part in _person.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    HangOne(part, made, legs, between);
                }
                if (made.Count > 0)
                {
                    _person.AddComponent<ClothInWind>().Configure(made.ToArray());
                }
            }

            void HangOne(SkinnedMeshRenderer part, List<Cloth> made, CapsuleCollider[] legs, ClothSphereColliderPair[] between)
            {
                if (!_rules.TryGetValue(part.name, out Free free))
                {
                    return;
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

                Matrix4x4 toPerson = _person.transform.worldToLocalMatrix * part.transform.localToWorldMatrix;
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
                if (most < 0.005f)
                {
                    throw new InvalidOperationException(
                        $"{part.name}: nothing of it hangs free. Held fast all over it is no cloth (P-0134)."
                    );
                }

                LikeCotton(part, cloth, limits);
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

            static void LikeCotton(SkinnedMeshRenderer part, Cloth cloth, ClothSkinningCoefficient[] limits)
            {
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
            }

            Transform Bone(string name) =>
                // bones only: parts of the body have names too
                _person.GetComponentsInChildren<Transform>(true).First(b => b.name.EndsWith(":" + name, StringComparison.Ordinal));

            float Y(string bone) => _person.transform.InverseTransformPoint(Bone(bone).position).y;

            float X(string bone) => Mathf.Abs(_person.transform.InverseTransformPoint(Bone(bone).position).x);

            static float Ramp(float from, float to, float y) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, y));

            float Sleeve(Vector3 p) =>
                Mathf.Abs(p.x) > _shoulder + 0.02f && p.y > _armpit - 0.14f
                    ? 0.010f * Ramp(_shoulder + 0.02f, _shoulder + 0.12f, Mathf.Abs(p.x))
                    : -1f; // -1: not on a sleeve
        }
    }
}
