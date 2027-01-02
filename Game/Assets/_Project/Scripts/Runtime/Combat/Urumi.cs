using System;
using Idukki.Player;
using Idukki.Rules.Combat;
using OpenWorld.Controls;
using OpenWorld.Core;
using OpenWorld.People;
using OpenWorld.Player;
using OpenWorld.Rules.Combat;
using OpenWorld.Rules.OnFoot;
using OpenWorld.Rules.People;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Idukki.Combat
{
    /// <summary>
    /// The urumi, the flexible sword of kalaripayattu: one long blade of spring steel, drawn and put away with one key; put away it is not to be seen (the
    /// owner's wish). Which stroke comes when is the rule's (Rules/Combat/Strokes). The hand is moved by <see cref="UrumiForm"/> and <see cref="UrumiRig"/>;
    /// the
    /// blade itself only by physics (<see cref="SteelRibbon"/>), and what it meets is <see cref="BladeTouch"/>'s. Whoever the steel really touches, fast
    /// enough,
    /// is cut: <see cref="Person.Struck"/>. Children never.
    /// </summary>
    [DefaultExecutionOrder(60)] // after the body has been posed for the frame
    public sealed partial class Urumi : MonoBehaviour, IStrikes
    {
        const float ThrownOut = 48f;

        [SerializeField]
        PlayerSession _player;

        [SerializeField]
        PlayerWalker _walker;

        [SerializeField]
        PlayerBody _body;

        [SerializeField]
        Material _steel;

        [SerializeField]
        Material _grip;

        [SerializeField]
        Material _sheen;

        [SerializeField]
        GameObject _bloodPrefab;

        [SerializeField]
        Material _stain;

        [SerializeField]
        Material _flesh;

        readonly Strokes _strokes = new Strokes(UrumiForm.Lasts);
        readonly Unwinding _unwinding = new Unwinding();
        readonly SteelRibbon _blade = new SteelRibbon();
        BladeTouch _touch;
        UrumiRig _rig;
        BladeLook _look;
        GameObject _hilt;
        GameControls _controls;
        UrumiPose _pose;
        UrumiPose _from;
        float _much;
        bool _begun;

        /// <summary>Somebody was cut: who, and whether it killed him.</summary>
        [AutoStaticsCleanup]
        public static event Action<Person, bool> Cut;

        [AutoStaticsCleanup]
        public static Urumi Instance { get; private set; }

        public bool Drawn { get; private set; }

        /// <summary>The stroke being made, 0 to 2, 3 for the whirl, or -1.</summary>
        public int Striking => _strokes.Now;

        /// <summary>The clip the body should play now, or null: a low stance when he strikes on the spot; walking, his legs go on walking.</summary>
        public string Clip =>
            Aiming && _walker && new Vector2(_walker.Velocity.x, _walker.Velocity.z).sqrMagnitude < 0.25f ? "Guard" : null;

        /// <summary>He faces what he strikes at. How far round he has turned in the leap, and how high he is in it.</summary>
        public bool Aiming => Striking != Strokes.None;

        public float Turn { get; private set; }

        public float Lift { get; private set; }

        /// <summary>How far the tip is from the hand. For tests.</summary>
        public float FurthestTip => Vector3.Distance(_blade.At[SteelRibbon.Nodes - 1].ToEngine(), _rig.Hand.position);

        public SteelRibbon Blade => _blade;

        bool OnFoot => _player && _player.Current == PlayerSession.Mode.OnFoot;

        public void Configure(
            PlayerSession player,
            PlayerWalker walker,
            PlayerBody body,
            Material steel,
            Material grip,
            Material sheen,
            GameObject blood,
            Material stain,
            Material flesh
        )
        {
            _player = player;
            _walker = walker;
            _body = body;
            _steel = steel;
            _grip = grip;
            _sheen = sheen;
            _bloodPrefab = blood;
            _stain = stain;
            _flesh = flesh;
        }

        /// <summary>Takes it in his hand, or puts it away.</summary>
        public void Draw(bool drawn)
        {
            if (drawn == Drawn)
            {
                return;
            }

            Show(drawn);
            EffectSounds.Play("Steel", _rig.Hand.position, 0.55f, 2f);
        }

        static GameObject Part(string name, PrimitiveType shape, Transform parent, Vector3 size, Material material)
        {
            GameObject g = GameObject.CreatePrimitive(shape);
            g.name = name;
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localScale = size;
            g.GetComponent<MeshRenderer>().sharedMaterial = material;
            return g;
        }

        void Awake()
        {
            Instance = this;
            InHisHands.Sword = this;
            _controls = GameControls.Instance;
            Gore.Use(_bloodPrefab, _stain, _flesh);
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                InHisHands.Sword = null;
            }

            _look?.Destroy();
        }

        void Start()
        {
            _rig = new UrumiRig(_body.GetComponent<Animator>(), _body.transform);
            _touch = new BladeTouch(_blade, _walker.transform);
            _look = new BladeLook(_steel, _sheen);
            _pose = UrumiForm.Stroke(0, 0f);
            _hilt = Part("Grip", PrimitiveType.Cylinder, transform, new Vector3(0.026f, 0.055f, 0.026f), _grip);
            GameObject guard = Part("Guard", PrimitiveType.Sphere, _hilt.transform, new Vector3(2.6f, 0.22f, 1.6f), _steel);
            guard.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            Show(false);
        }

        void Update()
        {
            if (!HandsFree())
            {
                if (Drawn && !OnFoot)
                {
                    Show(false);
                }

                Rest();
                return;
            }

            if (_controls.Weapon.WasPressedThisFrame())
            {
                Draw(!Drawn);
            }

            if (!Drawn || !_strokes.Step(_controls.Strike.WasPressedThisFrame(), _controls.Strike.IsPressed(), Time.deltaTime))
            {
                return;
            }

            _from = _pose;
            _from.Turn = 0f;
            _touch.NewStroke();
        }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (!Drawn || dt <= 0f)
            {
                return;
            }

            BladeGrip grip = Swing(dt);
            if (!_begun)
            {
                TakeInHand(grip);
            }

            _hilt.transform.SetPositionAndRotation(
                (grip.At - grip.Way * 0.06f).ToEngine(),
                Quaternion.LookRotation(grip.Edge.ToEngine(), grip.Way.ToEngine())
            );
            _unwinding.Step(Striking == Strokes.Whirl, _strokes.Time, FurthestTip, dt);
            _blade.ThrowOut(_walker.transform.position.ToRule(), _unwinding.Throws * ThrownOut * dt);
            _blade.Posts.Clear();
            if (!_unwinding.LetsBy)
            {
                _rig.Own(_blade.Posts);
            }

            _touch.People(Striking);
            _touch.Floor();
            _blade.Move(grip, dt, before => _look.Remember(_blade, Time.time, before));
            foreach (BladeHit hit in _blade.Hits)
            {
                Bite(hit);
            }

            _touch.Clash(Aiming);
            _touch.Sing();
            Shine();
        }

        bool HandsFree()
        {
            return OnFoot && _walker.enabled && !GameState.Stands && Afoot.HandsAreFree(_walker.Now);
        }

        void Show(bool drawn)
        {
            Drawn = drawn;
            _look.Show(drawn);
            _hilt.SetActive(drawn);
            _much = 0f;
            _begun = false;
            Rest();
        }

        void Rest()
        {
            _strokes.Stop();
            Turn = 0f;
            Lift = 0f;
        }

        // The hand on its way through the stroke, or sinking back to his side.
        BladeGrip Swing(float dt)
        {
            float time = _strokes.Time;
            if (Aiming)
            {
                UrumiPose to = Striking == Strokes.Whirl ? UrumiForm.Whirl(time * UrumiForm.Best.Rate) : UrumiForm.Stroke(Striking, time);
                _pose = UrumiPose.Blend(_from, to, Mathf.SmoothStep(0f, 1f, time / 0.12f));
            }
            else
            {
                _pose.Turn = 0f;
                _pose.Lift = 0f;
            }

            Turn = _pose.Turn;
            Lift = _pose.Lift;
            _much = Strokes.HandGoes(_much, Aiming, dt);
            return _rig.Pose(_pose, Mathf.SmoothStep(0f, 1f, _much), dt);
        }

        void TakeInHand(BladeGrip grip)
        {
            _blade.Posts.Clear();
            _rig.Own(_blade.Posts);
            _touch.LevelGround();
            _blade.Begin(grip);
            _begun = true;
        }

        void Bite(BladeHit hit)
        {
            Person p = _touch.Cut(hit);
            if (!p)
            {
                return;
            }

            Vector3 way = hit.Velocity.ToEngine();
            way.y *= 0.3f;
            var wound = new Wound
            {
                Part = hit.Part,
                At = hit.At,
                Way = way.normalized.ToRule(),
                Speed = hit.Velocity.Length(),
                From = _walker.transform.position.ToRule(),
                Leaps = Striking == Strokes.Leap,
            };
            bool dies = p.Struck(wound);
            Cut?.Invoke(p, dies);
        }

        void Shine()
        {
            Camera eye = Camera.main;
            Light sun = RenderSettings.sun;
            Color light = sun
                ? Color.Lerp(RenderSettings.ambientLight, sun.color, 0.6f) * Mathf.Clamp(sun.intensity, 0.15f, 1f)
                : Color.gray;
            _look.Draw(_blade, eye ? eye.transform.position : transform.position, light);
        }
    }
}
