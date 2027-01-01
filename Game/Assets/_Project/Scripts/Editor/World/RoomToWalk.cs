using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Hangs a mundu that is let down on the legs of a man of the village so that he can take full steps in it (P-0103). Each point goes with the leg it hangs
    /// on, and between the legs with both. Where that went over within a few centimetres, the back of the cloth came through its front at every full step.
    /// At the front it now goes over softly towards the hem; at the back it stays with the calf. Found by counting the faults at 24 moments of a step from
    /// eight sides for 25 ways of hanging it. The player's has the cloth itself to do this and is left as it is.
    /// </summary>
    static class RoomToWalk
    {
        const float AtTheThigh = 0.075f; // half the width over which it goes from one leg to the other, in metres
        const float AtTheHemInFront = 0.16f;
        const float AtTheHemBehind = 0.075f;
        const float Hem = 0.07f;
        const float OffTheCalf = 0.012f;

        static readonly string[] s_bones = { "Hips", "LeftUpLeg", "RightUpLeg", "LeftLeg", "RightLeg" };

        public static void Give(string gen, GameObject person)
        {
            foreach (SkinnedMeshRenderer cloth in person.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (cloth.name is "MunduDown" or "MunduBare" && cloth.sharedMesh)
                {
                    cloth.sharedMesh = Made($"{gen}/Characters/SM_{cloth.name}_Walks.asset", person, cloth);
                }
            }
        }

        // Made once for all of them.
        static Mesh Made(string path, GameObject person, SkinnedMeshRenderer cloth)
        {
            string from =
                AssetDatabase.GetAssetPath(cloth.sharedMesh)
                + AssetDatabase.GetAssetDependencyHash(AssetDatabase.GetAssetPath(cloth.sharedMesh));
            var there = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (there && there.name == Hash128.Compute(from).ToString())
            {
                return there;
            }

            Mesh mesh = Object.Instantiate(cloth.sharedMesh);
            Hang(mesh, cloth, person.transform.worldToLocalMatrix * cloth.transform.localToWorldMatrix);
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            mesh.name = Hash128.Compute(from).ToString();
            return mesh;
        }

        static void Hang(Mesh mesh, SkinnedMeshRenderer cloth, Matrix4x4 toHim)
        {
            int[] bones = s_bones.Select(b => System.Array.FindIndex(cloth.bones, t => t && t.name.Split(':').Last() == b)).ToArray();
            Vector3 knee = toHim.MultiplyPoint3x4(mesh.bindposes[bones[3]].inverse.GetPosition());
            Vector3[] points = mesh.vertices;
            BoneWeight[] weights = mesh.boneWeights;
            Matrix4x4 back = toHim.inverse;
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 at = toHim.MultiplyPoint3x4(points[i]);
                weights[i] = Weight(at, knee.y, OnTheHips(weights[i], bones[0]), bones);
                float low = Mathf.Clamp01((knee.y - at.y) / (knee.y - Hem));
                var fromTheLeg = new Vector3(at.x - Mathf.Sign(at.x) * Mathf.Abs(knee.x), 0f, at.z - knee.z);
                points[i] = back.MultiplyPoint3x4(at + fromTheLeg.normalized * (OffTheCalf * low * Mathf.Clamp01(Mathf.Abs(at.x) / 0.05f)));
            }

            mesh.vertices = points;
            mesh.boneWeights = weights;
        }

        static float OnTheHips(BoneWeight w, int hips)
        {
            return (w.boneIndex0 == hips ? w.weight0 : 0f)
                + (w.boneIndex1 == hips ? w.weight1 : 0f)
                + (w.boneIndex2 == hips ? w.weight2 : 0f)
                + (w.boneIndex3 == hips ? w.weight3 : 0f);
        }

        static BoneWeight Weight(Vector3 at, float knee, float hips, int[] bones)
        {
            float down = Mathf.Clamp01((knee + 0.1f - at.y) / (knee + 0.1f - Hem));
            float atTheHem = Mathf.Lerp(AtTheHemBehind, AtTheHemInFront, Mathf.SmoothStep(0f, 1f, at.z / 0.08f));
            float half = Mathf.Lerp(AtTheThigh, atTheHem, down);
            float left = Mathf.SmoothStep(1f, 0f, (at.x + half) / (2f * half));
            float shin = Mathf.SmoothStep(0f, 1f, (knee + 0.04f - at.y) / 0.16f);
            float leg = 1f - hips;
            (int Bone, float Much)[] all =
            {
                (bones[0], hips),
                (bones[1], leg * left * (1f - shin)),
                (bones[2], leg * (1f - left) * (1f - shin)),
                (bones[3], leg * left * shin),
                (bones[4], leg * (1f - left) * shin),
            };
            (int Bone, float Much)[] most = all.OrderByDescending(a => a.Much).Take(4).ToArray();
            float sum = most.Sum(a => a.Much);
            return new BoneWeight
            {
                boneIndex0 = most[0].Bone,
                weight0 = most[0].Much / sum,
                boneIndex1 = most[1].Bone,
                weight1 = most[1].Much / sum,
                boneIndex2 = most[2].Bone,
                weight2 = most[2].Much / sum,
                boneIndex3 = most[3].Bone,
                weight3 = most[3].Much / sum,
            };
        }
    }
}
