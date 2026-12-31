using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Idukki.Animals
{
    /// <summary>
    /// The body of a crocodile, moved bone by bone, so that the swing of the tail always fits its speed: a wave from the chest to the tip of the tail
    /// that grows as it goes. Swimming it folds its legs back along its body; walking, they go in opposite pairs.
    /// </summary>
    public sealed class CrocodileBody
    {
        static readonly string[] SpineBones = { "Hips", "Spine1", "Spine2", "Chest", "Neck", "Head" };
        static readonly string[] LegBones = { "FrontLeft", "HindRight", "FrontRight", "HindLeft" };

        readonly Transform _root;
        readonly Transform[] _spine;
        readonly Transform[] _tail;
        readonly Transform[] _upper;
        readonly Transform[] _lower;
        readonly Transform _jawBone;
        readonly Transform[] _bones;
        readonly Quaternion[] _rest;
        float _stroke;
        float _jaw;

        public CrocodileBody(Transform root)
        {
            _root = root;
            Dictionary<string, Transform> bones = root.GetComponentsInChildren<Transform>()
                .GroupBy(t => t.name)
                .ToDictionary(g => g.Key, g => g.First());
            _spine = Array.ConvertAll(SpineBones, name => bones[name]);
            _tail = Enumerable.Range(1, 8).Select(i => bones["Tail" + i]).ToArray();
            _upper = Array.ConvertAll(LegBones, name => bones[name + "Upper"]);
            _lower = Array.ConvertAll(LegBones, name => bones[name + "Lower"]);
            _jawBone = bones["Jaw"];
            _bones = _spine.Concat(_tail).Concat(_upper).Concat(_lower).Append(_jawBone).ToArray();
            _rest = Array.ConvertAll(_bones, b => b.localRotation);
        }

        /// <summary>The mouth shuts on what it has caught.</summary>
        public void Snap() => _jaw = 4f;

        /// <param name="speed">Metres a second.</param>
        /// <param name="dry">0 in the water, 1 on land.</param>
        /// <param name="bend">How far its body is bent into a turn, in degrees.</param>
        /// <param name="jaw">How far its mouth is to be open, in degrees.</param>
        public void Pose(float speed, float dry, float bend, float jaw, float dt)
        {
            for (int i = 0; i < _bones.Length; i++)
            {
                _bones[i].localRotation = _rest[i];
            }

            float go = Mathf.Clamp01(speed / 1.6f);
            _stroke += dt * (1.2f + (dry > 0.5f ? speed * 7f : 2.6f * Mathf.Sqrt(speed)));
            float swing = Mathf.Lerp(1.2f, 11f, go) * Mathf.Lerp(1f, 0.35f, dry);
            for (int i = 0; i < _tail.Length; i++)
            {
                Yaw(_tail[i], Mathf.Sin(_stroke * 2.1f - 0.75f * (i + 1)) * swing * (0.5f + 0.09f * i) - bend * 0.45f);
            }

            for (int i = 1; i < _spine.Length; i++)
            {
                Yaw(_spine[i], Mathf.Sin(_stroke * 2.1f + 0.6f * i) * swing * 0.18f + bend * 0.35f);
            }

            Mouth(jaw, dt);
            for (int i = 0; i < LegBones.Length; i++)
            {
                Leg(i, go, dry);
            }
        }

        void Mouth(float open, float dt)
        {
            _jaw = Mathf.MoveTowards(_jaw, open, (open > _jaw ? 160f : 420f) * dt);
            Vector3 side = _root.right;
            _jawBone.rotation = Quaternion.AngleAxis(_jaw, side) * _jawBone.rotation;
            Transform head = _spine[5];
            if (_jaw > 12f)
            {
                head.rotation = Quaternion.AngleAxis(-_jaw * 0.35f, side) * head.rotation;
            }
        }

        void Leg(int i, float go, float dry)
        {
            float left = LegBones[i].EndsWith("Left", StringComparison.Ordinal) ? 1f : -1f;
            float swim = 1f - dry;
            float at = _stroke + (i % 2 == 0 ? 0f : Mathf.PI) + (i > 1 ? Mathf.PI : 0f);
            float lift = Mathf.Max(0f, Mathf.Cos(at));
            Yaw(_upper[i], left * (-62f * swim * Mathf.Lerp(0.45f, 1f, go) + dry * go * 26f * Mathf.Sin(at)));
            _upper[i].rotation = Quaternion.AngleAxis(left * -14f * lift * dry * go, _root.forward) * _upper[i].rotation;
            Yaw(_lower[i], left * -38f * swim);
        }

        void Yaw(Transform bone, float degrees) => bone.rotation = Quaternion.AngleAxis(degrees, _root.up) * bone.rotation;
    }
}
