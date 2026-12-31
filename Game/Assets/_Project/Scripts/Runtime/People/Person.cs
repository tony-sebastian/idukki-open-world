using System.Collections.Generic;
using System.Linq;
using Idukki.Player;
using Idukki.Rules.People;
using Idukki.World;
using UnityEngine;

namespace Idukki.People
{
    /// <summary>
    /// Someone who lives here: an auto driver waiting by his vehicle, a shopkeeper at his door, a man walking along the road. He stands or walks his beat,
    /// turns to whoever comes up to him, and has something to say when spoken to. People far from the camera are neither drawn nor animated.
    /// What harms him and how he takes it, when he jumps aside, what he passes the time with: rules (Rules/People), shown by his parts (PersonParts). A
    /// child is never harmed.
    /// </summary>
    [RequireComponent(typeof(Animator)), DisallowMultipleComponent]
    public sealed class Person : MonoBehaviour
    {
        const float RunsAt = 3.5f;
        const float ErrandPace = 1.5f;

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

        Face _face;
        PersonHarm _harm;
        Umbrella _umbrella;
        PersonLegs _legs;
        PersonBody _body;
        PersonWounds _wounds;
        PersonLookOut _lookOut;
        PersonPastime _pastime;
        PersonHealth _health;
        Beat _beat;
        Vector3 _beatStart;
        Vector3? _errand;
        bool _leaving;
        float _moving;
        float _gone;
        float _owed;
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

        public bool Fights => _harm.Fights;

        /// <summary>Whether he hits back rather than runs.</summary>
        public bool Brave => PersonHealth.IsBrave(_child, Police, _woman, name.Contains("Old"), _voice);

        public Habit Does => _habit;

        public bool OnABench => Pastime.Sits && Pastime.AtIt;

        /// <summary>He rides in a vehicle.</summary>
        public bool Seated { get; private set; }

        /// <summary>Near enough to be drawn.</summary>
        public bool Shown => _body.Shown;

        /// <summary>His hands are full (a drummer at the festival): he neither turns to who comes up nor puts up an umbrella.</summary>
        public bool Busy { get; set; }

        public bool Walks => _walks;

        /// <summary>True while he has stopped to attend to the player.</summary>
        public bool Attending { get; private set; }

        bool Police => _role == Role.Police;

        internal PersonHealth Health => _health ??= new PersonHealth(_child, Police, _voice);

        PersonPastime Pastime => _pastime ??= new PersonPastime(_habit, _voice, _body);

        Beat Beat => _beat ??= new Beat(_voice);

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

        /// <summary>His body in its parts, for a blade or a fist that comes near; none for one without a human's bones.</summary>
        public BodyShape Shape => _harm.Shape;

        /// <summary>Everybody within so many metres of a place, now.</summary>
        public static Person[] Within(Vector3 at, float metres) => Everyone.Where(p => Vector3.Distance(p.transform.position, at) < metres).ToArray();

        /// <summary>He is cut. Returns whether he died. Nothing happens to a child.</summary>
        public bool Struck(Wound wound) => _harm.Cut(wound);

        /// <summary>Hit with a fist or a stick. Returns whether he fell. Nothing happens to a child.</summary>
        public bool Beaten(Vector3 from, BodyPart part, float force) => !Seated && _harm.Beat(from, part, force, Police || _voice % 2 == 0);

        /// <summary>A vehicle has run into him. A child is never touched: it is out of the way.</summary>
        public void RunInto(Vector3 velocity, float straightAtHim, BodyPart highest)
        {
            if (!Seated) _harm.RunInto(velocity, straightAtHim, highest);
        }

        /// <summary>He has seen something terrible and runs from it.</summary>
        public void Frighten(Vector3 from) => _harm.Frighten(from);

        /// <summary>A constable goes for the player with his stick, or is called off.</summary>
        public void Chase(bool on) => _harm.Chase(on);

        /// <summary>He is dead: nobody meets him any more.</summary>
        internal void IsGone() => Everyone.Remove(this);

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
            _body.Takes(false);
            transform.SetParent(vehicle, false);
            transform.SetLocalPositionAndRotation(seat, Quaternion.identity);
            _body.MovedEveryPicture(true);
            _body.MovedUnseen(true);
            _body.Draw(true);
            _body.Walk(0f, 1f);
            _body.Drive(true);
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
            _body.Takes(true);
            _body.MovedUnseen(false);
            _body.Drive(false);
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
            _face = GetComponent<Face>();
            _body = new PersonBody(gameObject);
            _legs = new PersonLegs(transform, _body.Own);
            _wounds = new PersonWounds(transform, _body, _legs, _woman);
            _lookOut = new PersonLookOut(transform, _body, _legs);
            _harm = new PersonHarm(this, _body, _wounds, _lookOut);
        }

        void OnEnable()
        {
            if (!Dead) Everyone.Add(this);
        }

        void OnDisable() => Everyone.Remove(this);

        void Start()
        {
            if (Pastime.Sits && _body.Own is CapsuleCollider c)
            {
                c.center = new Vector3(0f, 0.62f, 0.12f);
                c.height = 1.25f;
            }

            if (!Pastime.Sits) _legs.Step(Vector3.zero);
            _beatStart = transform.position;
            _line = _voice;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (Dead || Down)
            {
                Attending = false;
                _wounds.Lie(Health, dt);
                return;
            }

            if (Seated) return;
            Camera eye = Camera.main;
            float away = eye ? Vector3.Distance(eye.transform.position, transform.position) : 0f;
            if (_leaving) _gone += dt;
            if (Attention.IsGone(_gone, away)) Destroy(gameObject);
            _body.Draw(away < _drawnWithin);
            int every = Attention.Every(away, Health.Reeling > 0f || Fights);
            bool own = Shown && every == 1;
            _body.MovedEveryPicture(own);
            if (!Shown) return;
            _body.CastShadow(Attention.CastsAShadow(away));
            _body.Plant(Attention.FeelsTheGround(away));
            _owed += dt;
            if ((Time.frameCount + _voice) % every != 0) return;
            dt = _owed;
            _owed = 0f;
            Live(dt);
            if (!own) _body.Animator.Update(dt);
        }

        void LateUpdate()
        {
            if (OnABench && _body.Moves) _legs.ReachTheFloor(_body.Animator);
        }

        void Live(float dt)
        {
            PlayerSession player = PlayerSession.Instance;
            Vector3 toPlayer = player ? player.transform.position - transform.position : Vector3.zero;
            toPlayer.y = 0f;
            Attending = !Busy && player && player.Current == PlayerSession.Mode.OnFoot && toPlayer.magnitude < _noticesWithin;
            HoldUmbrella();
            if (_face) _face.Mood = Now().Mood();
            if (Health.Reeling > 0f)
            {
                _body.Animator.speed = 1f;
                if (Health.Steadies(dt)) _body.Play("Locomotion", 0.15f);
                return;
            }

            _lookOut.Look(_child, dt);
            PersonNow now = Now();
            if (KeepAtIt(now.HasTime, dt)) return;
            if (now.Pressed) Attending = false;
            float speed = Do(now.Which(), toPlayer, dt);
            _moving = Mathf.Lerp(_moving, speed, 1f - Mathf.Exp(-8f * dt));
            _body.Walk(_moving, Attention.LegsGo(_moving, _walkClipSpeed));
        }

        PersonNow Now()
        {
            return new PersonNow
            {
                Jumping = _lookOut.Jumping,
                Fights = Fights,
                Afraid = Afraid,
                HasAnErrand = _errand != null,
                Attending = Attending,
                WalksABeat = _walks,
                Sits = Pastime.Sits,
                Speaks = _face && _face.Speaks,
            };
        }

        // Returns how fast he goes by it.
        float Do(Turn turn, Vector3 toPlayer, float dt)
        {
            switch (turn)
            {
                case Turn.JumpAside:
                    return _lookOut.Step(_child, dt);
                case Turn.Fight:
                    return _harm.Fight(dt);
                case Turn.RunAway:
                    return RunAway(dt);
                case Turn.Errand:
                    return Errand(dt);
                case Turn.Attend:
                    Face(toPlayer, dt);
                    return 0f;
                case Turn.WalkBeat:
                    return WalkBeat(dt);
                default:
                    return 0f;
            }
        }

        void HoldUmbrella()
        {
            bool free = _role is Role.Bystander or Role.AutoDriver && !Busy && !OnABench && !Afraid && !Fights && Health.Reeling <= 0f;
            bool wants = Weather.Instance && Attention.TakesAnUmbrella(Weather.Instance.Raining, free, _child, _voice);
            if (wants && !_umbrella) _umbrella = gameObject.AddComponent<Umbrella>();
            if (_umbrella) _umbrella.Want(wants);
        }

        float RunAway(float dt)
        {
            Vector3 way = transform.position - _harm.AwayFrom;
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
            if (Pastime.Step(free, dt))
            {
                GetUpFromTheBench();
                return false;
            }

            if (!Pastime.AtIt) return false;
            _body.Walk(0f, 1f);
            _moving = 0f;
            return true;
        }

        void GetUpFromTheBench()
        {
            SetHabit(Habit.None);
            _body.Feel(true);
            _legs.Step(transform.forward * 0.45f);
            _beatStart = transform.position;
        }
    }
}
