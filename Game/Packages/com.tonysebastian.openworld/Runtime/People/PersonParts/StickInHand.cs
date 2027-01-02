using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OpenWorld.People
{
    /// <summary>The stick somebody fights with. It is made when he first takes one.</summary>
    public sealed partial class StickInHand
    {
        const float HeldAt = 0.34f;
        const float Thick = 0.014f;

        [AutoStaticsCleanup]
        static Material _wood;

        readonly Transform _owner;
        Transform _stick;

        public StickInHand(Transform owner) => _owner = owner;

        public void Show(bool shown)
        {
            if (shown && !_stick)
            {
                _stick = Make();
            }

            if (_stick)
            {
                _stick.gameObject.SetActive(shown);
            }
        }

        public void Hold(HandGrip hand)
        {
            hand.HoldOnTo(Thick, 1f);
            Vector3 way = hand.ThumbSide;
            _stick.SetPositionAndRotation(hand.InTheFist + way * HeldAt, Quaternion.FromToRotation(Vector3.up, way));
        }

        Transform Make()
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "Stick";
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(_owner, false);
            go.transform.localScale = new Vector3(Thick * 2f, 0.52f, Thick * 2f);
            var look = go.GetComponent<MeshRenderer>();
            look.sharedMaterial = Wood(look.sharedMaterial);
            return go.transform;
        }

        static Material Wood(Material like)
        {
            if (_wood)
            {
                return _wood;
            }

            _wood = new Material(like);
            _wood.SetColor("_BaseColor", new Color(0.36f, 0.22f, 0.10f));
            _wood.SetFloat("_Smoothness", 0.35f);
            return _wood;
        }
    }
}
