using UnityEngine;

namespace Idukki.Nature
{
    /// <summary>One bird: its body and its two wings, folded on the ground and spread in the air.</summary>
    public sealed class Bird
    {
        static readonly Vector3 FoldedWing = new Vector3(0.42f, 1f, 0.95f);

        readonly Transform _legs;

        Bird(Transform root, Transform left, Transform right, float phase, float seed)
        {
            Root = root;
            Left = left;
            Right = right;
            Phase = phase;
            Seed = seed;
            _legs = root.Find("Legs");
        }

        public Transform Root { get; }

        public Transform Left { get; }

        public Transform Right { get; }

        /// <summary>Where in its wing-beat it is, and what makes it differ from the others.</summary>
        public float Phase { get; }

        public float Seed { get; }

        /// <summary>Another of a kind, or null when its model is not whole.</summary>
        public static Bird Make(BirdLife.Kind kind, Transform parent, System.Random dice)
        {
            GameObject one = Object.Instantiate(kind.Prefab, parent);
            one.name = kind.Name;
            Transform left = one.transform.Find("WingL");
            Transform right = one.transform.Find("WingR");
            if (left && right)
            {
                return new Bird(one.transform, left, right, (float)dice.NextDouble(), (float)dice.NextDouble() * 100f);
            }

            Object.Destroy(one);
            return null;
        }

        public void Destroy()
        {
            if (Root)
            {
                Object.Destroy(Root.gameObject);
            }
        }

        public void Spread(float degreesUp)
        {
            Right.localRotation = Quaternion.Euler(0f, 0f, degreesUp);
            Left.localRotation = Quaternion.Euler(0f, 0f, -degreesUp);
        }

        public void Fold(bool folded)
        {
            if (_legs)
            {
                _legs.gameObject.SetActive(folded);
            }

            Vector3 size = folded ? FoldedWing : Vector3.one;
            Right.localScale = size;
            Left.localScale = new Vector3(-size.x, size.y, size.z);
            if (!folded)
            {
                return;
            }

            Right.localRotation = Quaternion.Euler(0f, 62f, -58f);
            Left.localRotation = Quaternion.Euler(0f, -62f, 58f);
        }
    }
}
