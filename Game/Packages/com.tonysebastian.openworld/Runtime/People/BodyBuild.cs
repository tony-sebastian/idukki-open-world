using System;
using UnityEngine;

namespace OpenWorld.People
{
    /// <summary>How somebody is built beside the man the shapes were measured on: what a blade or a fist meets of him is as thick as he is (BodyShape).
    /// Measured when his model is made (Tools/blender/new_person.py) and put on his prefab.</summary>
    public sealed class BodyBuild : MonoBehaviour
    {
        [Serializable]
        public struct Thickness
        {
            public float head;
            public float neck;
            public float chest;
            public float belly;
            public float upperArm;
            public float lowerArm;
            public float thigh;
            public float calf;
        }

        [SerializeField]
        Thickness _build;

        [SerializeField]
        float _eyes;

        /// <summary>How high his eyes are as he stands, in metres.</summary>
        public float Eyes => _eyes;

        public Thickness Build => _build;

        public void Configure(Thickness build, float eyes)
        {
            _build = build;
            _eyes = eyes;
        }
    }
}
