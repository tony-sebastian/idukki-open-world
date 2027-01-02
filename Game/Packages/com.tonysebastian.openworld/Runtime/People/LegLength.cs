using UnityEngine;

namespace OpenWorld.People
{
    /// <summary>How long somebody's legs are beside those the captured movements are measured on: as much longer are his steps in the same movement.</summary>
    public static class LegLength
    {
        const float Measured = 0.788f; // hip to ankle, in metres

        // By the bones and not by Unity's own size of him (humanScale), which goes by how high his hips are: the constable's legs are longer than that says,
        // and his feet slid (P-0101).
        public static float Of(Animator body)
        {
            if (!body.isHuman)
            {
                return body.transform.localScale.y;
            }

            Vector3 hip = body.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position;
            Vector3 knee = body.GetBoneTransform(HumanBodyBones.LeftLowerLeg).position;
            Vector3 ankle = body.GetBoneTransform(HumanBodyBones.LeftFoot).position;
            return (Vector3.Distance(hip, knee) + Vector3.Distance(knee, ankle)) / Measured;
        }
    }
}
