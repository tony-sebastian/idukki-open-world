using Idukki.World;
using UnityEngine;

namespace Idukki.People
{
    /// <summary>
    /// One of a drum troupe: the chenda hangs before him from his shoulder and he strikes its upper hide with two sticks, or he brings a pair of cymbals together. His arms are led by the beats of the music (World/Festival):
    /// a hand goes up as far as the time to its next stroke allows and is down on the beat. Legs and trunk keep the standing animation. In a fright the drum is let go.
    /// </summary>
    [RequireComponent(typeof(Person))]
    public sealed class Drummer : MonoBehaviour
    {
        // In his own space, metres: the middle of the drum's upper hide, and where cymbals meet.
        static readonly Vector3 Hide = new Vector3(0f, 0.95f, 0.41f), Meet = new Vector3(0f, 1.17f, 0.34f);
        const float Lean = 14f, HalfDrum = 0.28f, StickLength = 0.285f, Highest = 0.17f;

        [SerializeField] Festival _festival; [SerializeField] Transform _drum, _right, _left; [SerializeField] Material _cloth; [SerializeField] int _every = 2, _shift; [SerializeField] float _least;

        sealed class Arm
        {
            public Transform Upper, Lower, Hand; public HandGrip Grip; public float Side, Up;
            public void Reach(Vector3 to, Vector3 elbow)
            {
                Vector3 a = Upper.position; float l1 = Vector3.Distance(a, Lower.position), l2 = Vector3.Distance(Lower.position, Hand.position), d = Mathf.Clamp(Vector3.Distance(a, to), 0.12f, (l1 + l2) * 0.995f); Vector3 dir = (to - a).normalized, bend = Vector3.ProjectOnPlane(elbow, dir).normalized;
                float x = (l1 * l1 - l2 * l2 + d * d) / (2f * d), y = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - x * x)); Vector3 joint = a + dir * x + bend * y; Upper.rotation = Quaternion.FromToRotation(Lower.position - a, joint - a) * Upper.rotation; Lower.rotation = Quaternion.FromToRotation(Hand.position - Lower.position, a + dir * d - Lower.position) * Lower.rotation;
            }
        }

        Person _person; Animator _animator; Arm[] _arms; Transform _neck; Renderer[] _things; LineRenderer _strap; float _nod;

        public void Configure(Festival festival, Transform drum, Transform right, Transform left, int every, int shift, float least, Material cloth) { _festival = festival; _drum = drum; _right = right; _left = left; _every = every; _shift = shift; _least = least; _cloth = cloth; }
        public bool HasDrum => _drum;
        /// <summary>How far the tip of a stick is above the hide it strikes, or how far the cymbals are apart. For tests.</summary>
        public float Gap(bool right) { if (!_drum) return Vector3.Distance(_right.position, _left.position); Transform stick = right ? _right : _left; return Vector3.Dot(stick.TransformPoint(0f, StickLength, 0f) - (_drum.position + _drum.up * HalfDrum), _drum.up); }

        void Awake()
        {
            _person = GetComponent<Person>(); _animator = GetComponent<Animator>(); _person.Busy = true; if (!_animator.isHuman) { enabled = false; return; } _neck = _animator.GetBoneTransform(HumanBodyBones.Neck); _things = _drum ? new[] { _drum.GetComponent<Renderer>(), _right.GetComponent<Renderer>(), _left.GetComponent<Renderer>() } : new[] { _right.GetComponent<Renderer>(), _left.GetComponent<Renderer>() };
            Arm Of(bool right) => new Arm { Side = right ? 1f : -1f, Grip = new HandGrip(_animator, right), Upper = _animator.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm), Lower = _animator.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm), Hand = _animator.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand) }; _arms = new[] { Of(true), Of(false) };
        }

        void LateUpdate()
        {
            bool can = !(_person.Dead || _person.Down || _person.Afraid || _person.Fights), shown = can && _person.Shown; _person.Busy = can; foreach (Renderer r in _things) if (r.enabled != shown) r.enabled = shown; if (!shown || !_animator.enabled && _animator.cullingMode != AnimatorCullingMode.AlwaysAnimate) return;
            Quaternion turn = transform.rotation; float size = transform.localScale.y; Vector3 In(Vector3 own) => transform.position + turn * (own * size); if (_drum) { Quaternion hang = turn * Quaternion.Euler(-Lean, 0f, 0f); _drum.SetPositionAndRotation(In(Hide) - hang * Vector3.up * HalfDrum, hang); }
            if (_drum && _cloth) Strap(size, turn); float strong = 0f; foreach (Arm arm in _arms)
            {
                int hand = _drum && arm.Side < 0f ? 1 : 0, every = _drum ? _every * 2 : _every; float want = 0.05f; if (_festival && _festival.Beat(every, (_shift + hand * _every) % every, _least, out float since, out float until, out float force)) { float all = Mathf.Max(0.05f, since + until), u = Mathf.Clamp01(since / all); want = Mathf.Min(Highest * (0.55f + 0.45f * force), all * 0.55f) * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.85f)), 0.9f); strong = Mathf.Max(strong, force * Mathf.Clamp01(1f - since * 5f)); } arm.Up = want;
                Vector3 elbow = turn * new Vector3(arm.Side * (_drum ? 0.42f : 0.7f), -0.8f, -0.55f); Transform held = arm.Side > 0f ? _right : _left;
                if (_drum)
                {
                    Vector3 tip = _drum.position + _drum.up * (HalfDrum + 0.012f + arm.Up * 1.25f) + _drum.right * (arm.Side * 0.045f * size) + _drum.forward * (0.02f * size), fist = _drum.position + _drum.up * (HalfDrum + 0.085f + arm.Up * 0.55f) + turn * new Vector3(arm.Side * 0.17f, 0.02f, -0.17f) * size, along = (tip - fist).normalized;
                    Hold(arm, fist, elbow, Vector3.ProjectOnPlane(turn * new Vector3(arm.Side * 0.35f, -0.75f, 0.55f), along).normalized, along); held.SetPositionAndRotation(tip - along * StickLength, Quaternion.FromToRotation(Vector3.up, along) * turn);
                }
                else
                {
                    // Each fist holds its cymbal by the cord behind it; they meet flat, a little turned against each other.
                    Vector3 plate = In(Meet) + turn * new Vector3(arm.Side * (0.004f + arm.Up * 0.8f), 0f, 0f), fist = plate + turn * new Vector3(arm.Side * 0.085f, 0f, -0.01f); Hold(arm, fist, elbow, (turn * new Vector3(-arm.Side * 0.1f, 0.15f, 1f)).normalized, turn * Vector3.up); held.SetPositionAndRotation(plate, turn * Quaternion.Euler(0f, arm.Side > 0f ? 180f : 0f, 0f) * Quaternion.Euler(0f, 0f, 4f + arm.Up * 60f));
                }
            }
            _nod = Mathf.Lerp(_nod, strong, 1f - Mathf.Exp(-16f * Time.deltaTime)); if (_neck) _neck.rotation = Quaternion.AngleAxis(4f + 7f * _nod, transform.right) * _neck.rotation;          // he looks at his hands and keeps time with his head
        }

        // The band of cloth the drum hangs from: over the left shoulder, down the back and forward again under the right arm.
        void Strap(float size, Quaternion turn)
        {
            if (!_strap) { var band = new GameObject("Strap"); band.transform.SetParent(transform, false); _strap = band.AddComponent<LineRenderer>(); _strap.sharedMaterial = _cloth; _strap.useWorldSpace = true; _strap.widthMultiplier = 0.034f * size; _strap.positionCount = 9; _strap.numCornerVertices = 3; _strap.textureMode = LineTextureMode.Tile; System.Array.Resize(ref _things, _things.Length + 1); _things[^1] = _strap; }
            Vector3 neck = _neck.position, rim = _drum.position + _drum.up * 0.262f; Vector3 On(float x, float y, float z) => neck + turn * (new Vector3(x, y, z) * size); _strap.SetPosition(0, rim - _drum.right * 0.13f * size - _drum.forward * 0.07f * size); _strap.SetPosition(1, On(-0.105f, -0.24f, 0.165f)); _strap.SetPosition(2, On(-0.105f, -0.08f, 0.125f)); _strap.SetPosition(3, On(-0.110f, 0.012f, 0.03f)); _strap.SetPosition(4, On(-0.095f, -0.03f, -0.085f));
            _strap.SetPosition(5, On(0.02f, -0.18f, -0.135f)); _strap.SetPosition(6, On(0.13f, -0.32f, -0.075f)); _strap.SetPosition(7, On(0.165f, -0.38f, 0.05f)); _strap.SetPosition(8, rim + _drum.right * 0.13f * size - _drum.forward * 0.07f * size);
        }

        // Brings the closed fist to a place: the wrist is put where the fist then comes to lie.
        static void Hold(Arm arm, Vector3 fist, Vector3 elbow, Vector3 fingers, Vector3 thumb) { arm.Reach(fist - fingers * 0.07f, elbow); arm.Grip.Turn(fingers, thumb, 1f, 80f); arm.Grip.Close(0.95f); Quaternion palm = arm.Hand.rotation; arm.Reach(arm.Hand.position + fist - arm.Grip.Fist, elbow); arm.Hand.rotation = palm; }
    }
}
