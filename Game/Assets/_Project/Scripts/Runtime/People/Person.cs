using System.Collections.Generic;
using System.Linq;
using Idukki.Audio;
using Idukki.Combat;
using Idukki.Core;
using Idukki.Player;
using Idukki.Rules.People;
using Idukki.Vehicles;
using Idukki.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.People
{
    /// <summary>
    /// Someone who lives here: an auto driver waiting by his vehicle, a shopkeeper at his door, a man walking along the road. He stands or walks his beat,
    /// turns to whoever comes up to him, and has something to say when spoken to. People far from the camera are neither drawn nor animated.
    /// What harms him and how he takes it, when he jumps aside, what he passes the time with: rules (Rules/People). A child is never harmed.
    /// </summary>
    [RequireComponent(typeof(Animator)), DisallowMultipleComponent]
    public sealed class Person : MonoBehaviour
    {
        const float RunsAt = 3.5f;
        const float ErrandPace = 1.5f;

        static readonly int Speed = Animator.StringToHash("Speed");
        static readonly int Driving = Animator.StringToHash("Driving");
        static readonly List<Person> Everyone = new List<Person>();

        [SerializeField] Role _role;
        [SerializeField] bool _walks;
        [SerializeField] Vector3 _beatEnd;                    // the far end of a walker's beat, in the world; the near end is where he starts
        [SerializeField] float _pace = 1.3f, _walkClipSpeed = 1.47f;
        [SerializeField] float _noticesWithin = 4.5f;         // turns to the player inside this distance
        [SerializeField] float _drawnWithin = 110f;           // beyond this he is not drawn or animated
        [SerializeField] int _voice;                          // his number: which of his role's lines he starts with, and how he differs from others
        [SerializeField] bool _child;
        [SerializeField] bool _woman;
        [SerializeField] Habit _habit;

        Animator _animator;
        Renderer[] _renderers;
        Collider _own;
        FootPlacement _feet;
        Face _face;
        Fighter _fighter;
        Umbrella _umbrella;
        PersonLegs _legs;
        PersonHealth _health;
        Pastime _pastime;
        Beat _beat;
        Vector3 _beatStart, _awayFrom, _dodge, _thrown;
        Vector3? _errand;
        bool _shown = true, _near = true, _leaving;
        float _moving, _dodgeFor, _lookOut, _gone, _owed, _fallen;
        int _line;

        public enum Role
        {
            Bystander,
            AutoDriver,
            Shopkeeper,
            Police,
        }

        /// <summary>What somebody does when nothing else calls for him. The clip of that name plays.</summary>
        public enum Habit
        {
            None,
            Chat,
            Phone,
            FoldArms,
            Drink,
            Sit,
            SitTalk,
            Sweep,
        }

        /// <summary>Everybody in the world who is switched on.</summary>
        public static IReadOnlyList<Person> All => Everyone;

        /// <summary>Under age: no blade, vehicle or anything else in the game ever harms them. Set by the importer from the body, never from code that fights.</summary>
        public bool IsChild => _child;

        public Role Is => _role;

        public bool Dead => Health.Dead;

        /// <summary>Lying on the ground, knocked down but alive.</summary>
        public bool Down => Health.Down;

        /// <summary>Running from something.</summary>
        public bool Afraid => Health.Fear > 0f;

        public bool Fights => _fighter && _fighter.Active;

        /// <summary>Whether he hits back rather than runs.</summary>
        public bool Brave => PersonHealth.IsBrave(_child, Police, _woman, name.Contains("Old"), _voice);

        public Habit Does => _habit;

        public bool OnABench => Sits && Pastime.AtIt;

        /// <summary>He rides in a vehicle.</summary>
        public bool Seated { get; private set; }

        /// <summary>Near enough to be drawn.</summary>
        public bool Shown => _shown;

        /// <summary>His hands are full (a drummer at the festival): he neither turns to who comes up nor puts up an umbrella.</summary>
        public bool Busy { get; set; }

        public bool Walks => _walks;

        /// <summary>True while he has stopped to attend to the player.</summary>
        public bool Attending { get; private set; }

        bool Police => _role == Role.Police;

        bool Sits => _habit is Habit.Sit or Habit.SitTalk;

        PersonHealth Health => _health ??= new PersonHealth(_child, Police, _voice);

        Pastime Pastime => _pastime ??= new Pastime(_habit == Habit.Drink, _voice);

        Beat Beat => _beat ??= new Beat(_voice);

        Vector3 Chest => transform.position + Vector3.up * 1.25f;

        public void Configure(Role role, int voice, bool walks, Vector3 beatEnd, float walkClipSpeed)
        {
            _role = role;
            _voice = voice;
            _walks = walks;
            _beatEnd = beatEnd;
            _walkClipSpeed = walkClipSpeed;
            _health = null;
            _pastime = null;
            _beat = null;
        }

        public void SetChild()
        {
            _child = true;
            _health = null;
        }

        public void SetWoman() => _woman = true;

        public void SetHabit(Habit habit)
        {
            _habit = habit;
            _pastime = null;
        }

        /// <summary>How far off he is still drawn: someone inside a shop is not seen from the end of the street.</summary>
        public void SetSeenWithin(float metres) => _drawnWithin = metres;

        /// <summary>His beat has been moved with the square of the world he lives in (the importer).</summary>
        public void MoveBeat(Vector3 by) => _beatEnd += by;

        /// <summary>He is cut. Returns whether he died. Nothing happens to a child.</summary>
        public bool Struck(Vector3 from, Vector3 way, bool beheads)
        {
            Harm harm = Health.Cut(beheads, Brave);
            if (harm == Harm.None) return Dead;
            _awayFrom = from;
            FrightenOthers(30f, from);
            if (harm == Harm.Reels)
            {
                Bleed(way, 0.45f);
                Cry(Chest, 1f, 5f);
                Reel("Struck", true);
                return false;
            }

            Die(0.1f, 0f);
            _fallen = 1.35f;
            if (beheads && GameSettings.Gore) Behead(way);
            else
            {
                Bleed(way, 0.9f);
                Cry(Chest, 1f, 5f);
            }

            return true;
        }

        /// <summary>Hit with a fist or a stick. Returns whether he fell. Nothing happens to a child.</summary>
        public bool Beaten(Vector3 from, float force)
        {
            Harm harm = Seated ? Harm.None : Health.Beat(force, Brave);
            if (harm == Harm.None) return false;
            _awayFrom = from;
            Cry(transform.position + Vector3.up * 1.5f, 0.8f, 4f);
            FrightenOthers(14f, from);
            if (harm == Harm.Falls) Fall(Vector3.zero);
            else Reel("Reel", Police || _voice % 2 == 0);
            return harm == Harm.Falls;
        }

        /// <summary>A vehicle has run into him. A child is never touched: it is out of the way.</summary>
        public void RunInto(Vector3 velocity)
        {
            velocity.y = 0f;
            Harm harm = Seated ? Harm.None : Health.RunInto(velocity.magnitude);
            if (harm == Harm.StepsAside) Dodge(Vector3.Cross(Vector3.up, velocity.normalized));
            if (harm is Harm.None or Harm.StepsAside) return;
            Cry(transform.position + Vector3.up, 1f, 5f);
            FrightenOthers(25f, transform.position);
            if (harm == Harm.Falls)
            {
                Fall(velocity * 0.45f);
                return;
            }

            _thrown = velocity * 0.6f;
            Die(0.05f, 0.25f);
            _fallen = 0.9f;
        }

        /// <summary>He has seen something terrible and runs from it.</summary>
        public void Frighten(Vector3 from)
        {
            if (Health.Frighten(Fights)) _awayFrom = from;
        }

        /// <summary>A constable goes for the player with his stick, or is called off.</summary>
        public void Chase(bool on)
        {
            if (on) _fighter = Fighter.Begin(this, true, true);
            else if (_fighter) _fighter.End();
        }

        /// <summary>Goes a way at a speed, round what stands in it. Returns the speed.</summary>
        public float Go(Vector3 way, float speed, float dt)
        {
            _legs.Go(way, speed, dt);
            return speed;
        }

        public void Face(Vector3 direction, float dt) => _legs.Face(direction, dt);

        /// <summary>He stops on his way for so long, and then goes on.</summary>
        public void StandStill(float seconds) => Beat.StandStill(seconds);

        /// <summary>Walks to a place of his own accord, or, with null, goes back to what he was doing.</summary>
        public void GoTo(Vector3? place)
        {
            _errand = place;
            if (place == null) BeginBeatHere();
        }

        /// <summary>Takes a seat in a vehicle and travels with it.</summary>
        public void Sit(Transform vehicle, Vector3 seat)
        {
            _errand = null;
            Seated = true;
            Attending = false;
            HasBody(false);
            transform.SetParent(vehicle, false);
            transform.SetLocalPositionAndRotation(seat, Quaternion.identity);
            _animator.speed = 1f;
            _animator.enabled = true;
            _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Draw(true);
            _animator.SetFloat(Speed, 0f);
            _animator.SetBool(Driving, true);
            _animator.Play("Drive");
        }

        /// <summary>Gets down at a place and walks away towards another; once out of sight he is gone.</summary>
        public void GetDown(Vector3 at, Vector3 towards)
        {
            Seated = false;
            _leaving = true;
            _walks = false;
            transform.SetParent(null, true);
            Vector3 way = towards - at;
            way.y = 0f;
            transform.SetPositionAndRotation(_legs.OnTheGround(at), Quaternion.LookRotation(way.sqrMagnitude > 0.01f ? way : Vector3.forward));
            HasBody(true);
            _animator.SetBool(Driving, false);
            _animator.cullingMode = AnimatorCullingMode.CullCompletely;
            _animator.Play("Locomotion");
            _errand = towards;
        }

        /// <summary>What he says when spoken to: the words as said, and what they mean. Each time, the next thing he has to say.</summary>
        public (string said, string means) Speak()
        {
            (string said, string means)[] lines = Lines.For(_role);
            return lines[_line++ % lines.Length];
        }

        void Awake()
        {
            _animator = GetComponent<Animator>();
            _renderers = GetComponentsInChildren<Renderer>();
            _own = GetComponent<Collider>();
            _feet = GetComponent<FootPlacement>();
            _face = GetComponent<Face>();
            _legs = new PersonLegs(transform, _own);
        }

        void OnEnable()
        {
            if (!Dead) Everyone.Add(this);
        }

        void OnDisable() => Everyone.Remove(this);

        void Start()
        {
            if (Sits && _own is CapsuleCollider c)
            {
                c.center = new Vector3(0f, 0.62f, 0.12f);
                c.height = 1.25f;
            }

            if (!Sits) _legs.Step(Vector3.zero);
            _beatStart = transform.position;
            _line = _voice;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (Dead || Down)
            {
                Slide(dt);
                if (Dead) HitTheGround(dt);
                else Lie(dt);
                return;
            }

            if (Seated) return;
            Camera eye = Camera.main;
            float away = eye ? Vector3.Distance(eye.transform.position, transform.position) : 0f;
            if (_leaving) _gone += dt;
            if (Attention.IsGone(_gone, away)) Destroy(gameObject);
            Draw(away < _drawnWithin);
            int every = Attention.Every(away, Health.Reeling > 0f || Fights);
            bool own = _shown && every == 1;
            if (_animator.enabled != own) _animator.enabled = own;
            if (!_shown) return;
            CastShadow(Attention.CastsAShadow(away));
            if (_feet) _feet.Planted = Attention.FeelsTheGround(away);
            _owed += dt;
            if ((Time.frameCount + _voice) % every != 0) return;
            dt = _owed;
            _owed = 0f;
            Live(dt);
            if (!own) _animator.Update(dt);
        }

        void LateUpdate()
        {
            if (!OnABench || !_animator.isHuman) return;
            bool moves = _animator.cullingMode == AnimatorCullingMode.AlwaysAnimate || (_renderers.Length > 0 && _renderers[0].isVisible);
            if (moves) _legs.ReachTheFloor(_animator);
        }

        void Live(float dt)
        {
            PlayerSession player = PlayerSession.Instance;
            Vector3 toPlayer = player ? player.transform.position - transform.position : Vector3.zero;
            toPlayer.y = 0f;
            Attending = !Busy && player && player.Current == PlayerSession.Mode.OnFoot && toPlayer.magnitude < _noticesWithin;
            HoldUmbrella();
            if (_face) _face.Mood = Mood();
            if (Health.Reeling > 0f)
            {
                _animator.speed = 1f;
                if (Health.Steadies(dt)) _animator.CrossFadeInFixedTime("Locomotion", 0.15f, 0);
                return;
            }

            LookOut(dt);
            bool pressed = _dodgeFor > 0f || Fights || Afraid || _errand != null;
            if (KeepAtIt(!pressed && (Sits || !Attending), dt)) return;
            float speed = pressed ? Hurry(dt) : Attending ? Attend(toPlayer, dt) : _walks ? WalkBeat(dt) : 0f;
            _moving = Mathf.Lerp(_moving, speed, 1f - Mathf.Exp(-8f * dt));
            _animator.SetFloat(Speed, _moving);
            _animator.speed = Attention.LegsGo(_moving, _walkClipSpeed);
        }

        float Mood()
        {
            if (Afraid || Fights) return -1f;
            if (_face.Speaks) return 0.7f;
            return Attending ? 0.35f : 0f;
        }

        void HoldUmbrella()
        {
            bool free = _role is Role.Bystander or Role.AutoDriver && !Busy && !OnABench && !Afraid && !Fights && Health.Reeling <= 0f;
            bool wants = Weather.Instance && Attention.TakesAnUmbrella(Weather.Instance.Raining, free, _child, _voice);
            if (wants && !_umbrella) _umbrella = gameObject.AddComponent<Umbrella>();
            if (_umbrella) _umbrella.Want(wants);
        }

        float Attend(Vector3 toPlayer, float dt)
        {
            Face(toPlayer, dt);
            return 0f;
        }

        // Something will not wait: a vehicle, a fight, a fright, or where he has to go; in that order.
        float Hurry(float dt)
        {
            Attending = false;
            if (_dodgeFor > 0f)
            {
                _dodgeFor -= dt;
                float quick = OutOfTheWay.Quick(_child);
                _legs.Step(_dodge * (quick * dt), 0.6f);
                Face(_dodge, dt * 3f);
                return quick;
            }

            if (Fights) return _fighter.Step(dt);
            return Afraid ? RunAway(dt) : Errand(dt);
        }

        float RunAway(float dt)
        {
            Vector3 way = transform.position - _awayFrom;
            way.y = 0f;
            _legs.Go(way.sqrMagnitude < 0.01f ? transform.forward : way, RunsAt, dt);
            if (Health.CalmsDown(dt)) BeginBeatHere();
            return RunsAt;
        }

        float Errand(float dt)
        {
            Vector3 to = _errand.Value - transform.position;
            to.y = 0f;
            if (to.magnitude > 0.35f) return _legs.Towards(to, ErrandPace, dt);
            if (_leaving) _errand = null;
            return 0f;
        }

        float WalkBeat(float dt)
        {
            Vector3 to = (Beat.Outbound ? _beatEnd : _beatStart) - transform.position;
            to.y = 0f;
            return Beat.Walks(to.magnitude, dt) ? _legs.Towards(to, _pace, dt) : 0f;
        }

        void BeginBeatHere()
        {
            _beatStart = transform.position;
            Beat.Restart();
        }

        // Keeps at what he passes the time with, and drops it when it cannot be done now. Returns whether he is at it: then he neither turns nor walks.
        bool KeepAtIt(bool free, float dt)
        {
            if (_habit == Habit.None) return false;
            switch (Pastime.Step(free, dt))
            {
                case PastimeNews.Begins:
                    if (Sits && _feet) _feet.enabled = false;
                    _animator.CrossFadeInFixedTime(_habit.ToString(), Sits ? 0f : 0.35f, 0, _habit == Habit.Drink ? 0f : _voice * 0.37f % 1.5f);
                    break;
                case PastimeNews.DrinksAgain:
                    _animator.CrossFadeInFixedTime(_habit.ToString(), 0.3f, 0, 0f);
                    break;
                case PastimeNews.LowersIt:
                    _animator.CrossFadeInFixedTime("Locomotion", 0.4f, 0);
                    break;
                case PastimeNews.Drops:
                    _animator.CrossFadeInFixedTime("Locomotion", 0.25f, 0);
                    if (Sits) GetUpFromTheBench();
                    break;
            }

            if (_habit == Habit.None || !Pastime.AtIt) return false;
            _animator.SetFloat(Speed, 0f);
            _animator.speed = 1f;
            _moving = 0f;
            return true;
        }

        void GetUpFromTheBench()
        {
            SetHabit(Habit.None);
            if (_feet) _feet.enabled = true;
            _legs.Step(transform.forward * 0.45f);
            _beatStart = transform.position;
        }

        // Looks out for vehicles, and jumps aside for one, to the side he is already on.
        void LookOut(float dt)
        {
            _lookOut -= dt;
            if (_lookOut > 0f) return;
            _lookOut = OutOfTheWay.LooksEvery;
            bool close = false;
            foreach (VehicleController v in VehicleController.All)
            {
                Vector3 to = v ? transform.position - v.transform.position : Vector3.up * 99f;
                if (Mathf.Abs(to.y) > 3f) continue;
                to.y = 0f;
                close |= to.magnitude < OutOfTheWay.CloseTo;
                if (to.magnitude < OutOfTheWay.LooksWithin && JumpsFor(v, to)) break;
            }

            if (_child && _own) _own.enabled = !close;
        }

        bool JumpsFor(VehicleController v, Vector3 to)
        {
            Vector3 going = v.Velocity;
            going.y = 0f;
            float speed = going.magnitude;
            going.Normalize();
            float ahead = Vector3.Dot(to, going);
            Vector3 aside = to - going * ahead;
            if (!OutOfTheWay.Jumps(_child, ahead, aside.magnitude, speed)) return false;
            Dodge(aside.sqrMagnitude > 0.02f ? aside : Vector3.Cross(Vector3.up, going));
            return true;
        }

        void Dodge(Vector3 way)
        {
            way.y = 0f;
            _dodge = way.normalized;
            _dodgeFor = OutOfTheWay.Lasts;
        }

        void Reel(string clip, bool stick)
        {
            _animator.enabled = true;
            _animator.CrossFadeInFixedTime(clip, 0.05f, 0);
            if (Brave) _fighter = Fighter.Begin(this, stick, Police);
        }

        void Fall(Vector3 thrown)
        {
            if (_fighter) _fighter.End();
            GoDown(thrown, 0.08f, thrown == Vector3.zero ? 0f : 0.2f);
        }

        void Die(float fade, float from)
        {
            GoDown(_thrown, fade, from);
            _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Everyone.Remove(this);
        }

        void GoDown(Vector3 thrown, float fade, float from)
        {
            _thrown = thrown;
            Attending = false;
            HasBody(false);
            _animator.enabled = true;
            _animator.speed = 1f;
            _animator.CrossFadeInFixedTime("Death", fade, 0, from);
        }

        void Lie(float dt)
        {
            _animator.enabled = true;
            Rising now = Health.Lie(dt);
            if (now == Rising.GetsUp) _animator.CrossFadeInFixedTime("Rise", 0.35f, 0);
            if (now != Rising.Stands) return;
            HasBody(true);
            _animator.CrossFadeInFixedTime("Locomotion", 0.25f, 0);
        }

        void Slide(float dt)
        {
            if (_thrown.sqrMagnitude < 0.05f) return;
            _legs.Step(_thrown * dt);
            _thrown = Vector3.MoveTowards(_thrown, Vector3.zero, 11f * dt);
        }

        void HitTheGround(float dt)
        {
            if (_fallen <= 0f) return;
            _fallen -= dt;
            if (_fallen > 0f) return;
            EffectSounds.Play("Body_Fall", transform.position, 0.9f, 3f);
            if (!GameSettings.Gore) return;
            for (int i = 0; i < 3; i++) Gore.Stain(transform.position + Vector3.up + Random.insideUnitSphere * 0.4f, 0.9f);
        }

        void Behead(Vector3 way)
        {
            Gore.Behead(_animator, way);
            Transform neck = _animator.GetBoneTransform(HumanBodyBones.Neck);
            Gore.Spray(neck ? neck.position : Chest, Vector3.up * 2f + way, 1f, neck);
        }

        void Bleed(Vector3 way, float much)
        {
            if (GameSettings.Gore) Gore.Spray(Chest, way, much);
        }

        void Cry(Vector3 at, float loud, float near) => EffectSounds.Play(_woman ? "Hurt_Woman" : "Hurt_Man", at, loud, near);

        void FrightenOthers(float within, Vector3 from)
        {
            foreach (Person other in Everyone.ToArray())
            {
                if (other != this && Vector3.Distance(other.transform.position, transform.position) < within) other.Frighten(from);
            }
        }

        // What others can run into, and feet that feel the ground.
        void HasBody(bool has)
        {
            if (_own) _own.enabled = has;
            if (_feet) _feet.enabled = has;
        }

        void Draw(bool shown)
        {
            if (shown == _shown) return;
            _shown = shown;
            foreach (Renderer r in _renderers) r.enabled = shown;
        }

        void CastShadow(bool near)
        {
            if (near == _near) return;
            _near = near;
            foreach (Renderer r in _renderers) r.shadowCastingMode = near ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }
    }
}
