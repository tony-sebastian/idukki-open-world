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

        public static void Dress(GameObject person)
        {
            Transform Bone(string name) => person.GetComponentsInChildren<Transform>(true).First(b => b.name.EndsWith(":" + name));          // bones only: parts of the body have names too
            float Y(string bone) => person.transform.InverseTransformPoint(Bone(bone).position).y; float X(string bone) => Mathf.Abs(person.transform.InverseTransformPoint(Bone(bone).position).x);
            float hips = Y("Hips"), waist = hips + 0.11f, knee = Y("LeftLeg"), ankle = Y("LeftFoot"), armpit = Y("LeftArm") - 0.08f, neck = Y("Neck"), shoulder = X("LeftArm"), tail = hips - 0.095f;
            float Ramp(float from, float to, float y) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, y));
            float Sleeve(Vector3 p) => Mathf.Abs(p.x) > shoulder + 0.02f && p.y > armpit - 0.14f ? 0.010f * Ramp(shoulder + 0.02f, shoulder + 0.12f, Mathf.Abs(p.x)) : -1f;          // -1: not on a sleeve
            var rules = new Dictionary<string, Free>
            {
                // folded up: held from the waist to the seat, freer down to the fold at the knee
                ["Mundu"] = p => 0.055f * Ramp(waist - 0.12f, knee, p.y),
                ["MunduOverShirt"] = p => 0.055f * Ramp(waist - 0.12f, knee, p.y),
                // let down: held at the waist, freest at the hem
                ["MunduDown"] = p => 0.075f * Ramp(waist - 0.12f, ankle + 0.05f, p.y),
                // the same, whole, as he wears it without a shirt
                ["MunduBare"] = p => 0.075f * Ramp(waist - 0.12f, ankle + 0.05f, p.y),
                // the shirt worn out: held at collar and shoulders, the tail free
                ["Clothes"] = p => p.y > neck - 0.03f ? 0f : Sleeve(p) >= 0f ? Sleeve(p) : 0.035f * Ramp(armpit - 0.10f, tail, p.y),
                // the shirt tucked in: held at the waist as well, a little play in the fullness above it
                ["ClothesTucked"] = p => p.y > neck - 0.03f ? 0f : Sleeve(p) >= 0f ? Sleeve(p) : 0.016f * Ramp(armpit - 0.10f, waist + 0.10f, p.y) * Ramp(waist + 0.005f, waist + 0.06f, p.y),
            };
            var made = new List<Cloth>();
            foreach (SkinnedMeshRenderer part in person.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!rules.TryGetValue(part.name, out Free free)) continue;
                var cloth = part.gameObject.AddComponent<Cloth>(); Vector3[] own = part.sharedMesh.vertices; ClothSkinningCoefficient[] limits = cloth.coefficients;
                // Cloth counts points that share a place as one, in the order the mesh first names them.
                var seen = new Dictionary<Vector3, int>(); var places = new List<Vector3>(); foreach (Vector3 v in own) if (!seen.ContainsKey(v)) { seen[v] = places.Count; places.Add(v); }
                if (places.Count != limits.Length) throw new System.InvalidOperationException($"{part.name}: the cloth has {limits.Length} points and the mesh {places.Count} places; they cannot be matched.");
                Matrix4x4 toPerson = person.transform.worldToLocalMatrix * part.transform.localToWorldMatrix; float most = 0f;
                // How far a point may sink in from where the skeleton holds it. A shirt hangs 6 mm off the mundu and the skin under its tail:
                // let in 12 mm like the rest, its tail fell in on the forward hip as he stood and the mundu or the boxer came through it.
                float inward = part.name.StartsWith("Clothes") ? 0.003f : 0.012f;
                for (int i = 0; i < limits.Length; i++) { float d = Mathf.Max(0f, free(toPerson.MultiplyPoint3x4(places[i]))); limits[i].maxDistance = d; limits[i].collisionSphereDistance = inward; most = Mathf.Max(most, d); }
                cloth.coefficients = limits;
                cloth.stretchingStiffness = 1f; cloth.bendingStiffness = 0.65f; cloth.damping = 0.22f; cloth.useGravity = true; cloth.friction = 0.3f; cloth.worldVelocityScale = 0.6f; cloth.worldAccelerationScale = 0.8f;
                cloth.clothSolverFrequency = 90f; cloth.sleepThreshold = 0f; cloth.useVirtualParticles = 0f; made.Add(cloth);
                Debug.Log($"IDUKKI_CLOTH {part.name}: {limits.Length} points, {limits.Count(l => l.maxDistance > 0.001f)} free, up to {most * 100f:0.0} cm");
            }
            if (made.Count > 0) person.AddComponent<ClothInWind>().Configure(made.ToArray());
        }
    }
}
