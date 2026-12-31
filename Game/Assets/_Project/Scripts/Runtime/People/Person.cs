using System.Collections.Generic;
using System.Linq;
using Idukki.Rules.People;
using Idukki.World;
using Unity.Scripting.LifecycleManagement;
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
    public sealed partial class Person : MonoBehaviour
    {
        [AutoStaticsCleanup]
        static readonly List<Person> Everyone = new List<Person>();

        [SerializeField]
        Role _role;

        [SerializeField]
        bool _walks;

        [SerializeField]
        Vector3 _beatEnd; // the far end of a walker's beat, in the world; the near end is where he starts

        [SerializeField]
        readonly float _pace = 1.3f;

        [SerializeField]
        float _walkClipSpeed = 1.47f;

        [SerializeField]
        readonly float _noticesWithin = 4.5f; // turns to the player inside this distance

        [SerializeField]
        float _drawnWithin = 110f; // beyond this he is not drawn or animated

        [SerializeField]
        int _voice; // his number: which of his role's lines he starts with, and how he differs from others

        [SerializeField]
        bool _child;

        [SerializeField]
        bool _woman;

        [SerializeField]
        Habit _habit;

        PersonHarm _harm;
        PersonUmbrella _umbrella;
        PersonLegs _legs;
        PersonBody _body;
        PersonWounds _wounds;
        PersonLookOut _lookOut;
        PersonPastime _pastime;
        PersonHealth _health;
        PersonWays _ways;
        float _moving;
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

        /// <summary>Under age: no blade, vehicle or anything else in the game ever harms them. Set by the importer from the body, never from code that
        /// fights.</summary>
        public bool IsChild => _child;

        public bool IsWoman => _woman;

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

        public bool OnABench => Pastime.OnABench;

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

        PersonWays Ways => _ways ??= new PersonWays(transform, _legs, _voice);

        public void Configure(Role role, int voice, bool walks, Vector3 beatEnd, float walkClipSpeed)
        {
            _role = role;
            _voice = voice;
            _walks = walks;
            _beatEnd = beatEnd;
            _walkClipSpeed = walkClipSpeed;
            _health = null;
            _pastime = null;
            _ways = null;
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
        public static Person[] Within(Vector3 at, float metres) =>
            Everyone.Where(p => Vector3.Distance(p.transform.position, at) < metres).ToArray();

        /// <summary>He is cut. Returns whether he died. Nothing happens to a child.</summary>
        public bool Struck(Wound wound) => _harm.Cut(wound);

        /// <summary>Hit with a fist or a stick. Returns whether he fell. Nothing happens to a child.</summary>
        public bool Beaten(Vector3 from, BodyPart part, float force) =>
            _harm.Beat(from, part, force, PersonHealth.TakesAStick(Police, _voice));

        /// <summary>A vehicle has run into him. A child is never touched: it is out of the way.</summary>
        public void RunInto(Vector3 velocity, float straightAtHim, BodyPart highest) => _harm.RunInto(velocity, straightAtHim, highest);

        /// <summary>He has seen something terrible and runs from it.</summary>
        public void Frighten(Vector3 from) => _harm.Frighten(from);

        /// <summary>A constable goes for the player with his stick, or is called off.</summary>
        public void Chase(bool on) => _harm.Chase(on);

        /// <summary>He is dead: nobody meets him any more.</summary>
        internal void IsGone() => Everyone.Remove(this);

        /// <summary>Goes a way at a speed, round what stands in it. Returns the speed.</summary>
        public float Go(Vector3 way, float speed, float dt)
        {
            return _legs.Go(way, speed, dt);
        }

        /// <summary>Back to standing and walking, from a stroke.</summary>
        internal void Stand(float fade) => _body.Stand(fade);

        public void Face(Vector3 direction, float dt) => _legs.Face(direction, dt);

        /// <summary>He stops on his way for so long, and then goes on.</summary>
        public void StandStill(float seconds) => Ways.StandStill(seconds);

        /// <summary>Walks to a place of his own accord, or, with null, goes back to what he was doing.</summary>
        public void GoTo(Vector3? place) => Ways.GoTo(place);

        /// <summary>Takes a seat in a vehicle and travels with it.</summary>
        public void Sit(Transform vehicle, Vector3 seat)
        {
            Ways.Forget();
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
            _walks = false;
            transform.SetParent(null, true);
            Ways.Leave(at, towards);
            _body.Takes(true);
            _body.MovedUnseen(false);
            _body.Drive(false);
        }

        /// <summary>What he says when spoken to: the words as said, and what they mean. Each time, the next thing he has to say.</summary>
        public (string said, string means) Speak()
        {
            (string said, string means)[] lines = Lines.For(_role);
            return lines[_line++ % lines.Length];
        }

        void Awake()
        {
            _body = new PersonBody(gameObject);
            _legs = new PersonLegs(transform, _body.Own);
            _wounds = new PersonWounds(transform, _body, _legs, _woman);
            _lookOut = new PersonLookOut(transform, _body, _legs);
            _umbrella = new PersonUmbrella(this);
            _harm = new PersonHarm(this, _body, _legs, _wounds, _lookOut);
        }

        void OnEnable()
        {
            if (!Dead)
            {
                Everyone.Add(this);
            }
        }

        void OnDisable() => Everyone.Remove(this);

        void Start()
        {
            if (Pastime.Sits)
            {
                _body.SitsLow();
            }
            else
            {
                _legs.Step(Vector3.zero);
            }

            Ways.BeginHere();
            _line = _voice;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (Health.Lies)
            {
                Attending = false;
                _wounds.Lie(Health, dt);
                return;
            }

            if (Seated)
            {
                return;
            }

            float away = InView.Away(transform.position);
            if (Attention.IsGone(Ways.GoneFor(dt), away))
            {
                Destroy(gameObject);
            }

            int every = Attention.Every(away, Health.Reeling > 0f || Fights);
            if (!_body.SeenFrom(away, _drawnWithin, every == 1))
            {
                return;
            }

            _owed += dt;
            if ((Time.frameCount + _voice) % every != 0)
            {
                return;
            }

            dt = _owed;
            _owed = 0f;
            Live(dt);
            if (every > 1)
            {
                _body.Animator.Update(dt);
            }
        }

        void LateUpdate()
        {
            if (OnABench)
            {
                _legs.ReachTheFloor(_body);
            }

            _wounds.Ease(Time.deltaTime);
        }

        void Live(float dt)
        {
            Attending = ThePlayer.ComesUpTo(transform.position, _noticesWithin, out Vector3 toPlayer) && !Busy;
            _umbrella.Step(Now().HandsAreFree, _voice);
            _body.Looks(Now().Mood());
            if (_wounds.Reels(Health, dt))
            {
                return;
            }

            _lookOut.Look(_child, dt);
            PersonNow now = Now();
            if (KeepAtIt(now.HasTime, dt))
            {
                return;
            }

            if (now.Pressed)
            {
                Attending = false;
            }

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
                HasAnErrand = Ways.HasAnErrand,
                Attending = Attending,
                WalksABeat = _walks,
                Sits = Pastime.Sits,
                OnABench = OnABench,
                Busy = Busy,
                Reels = Health.Reeling > 0f,
                Speaks = _body.Speaks,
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
                    return Ways.Errand(dt);
                case Turn.Attend:
                    Face(toPlayer, dt);
                    return 0f;
                case Turn.WalkBeat:
                    return Ways.Beat(_beatEnd, _pace, dt);
                default:
                    return 0f;
            }
        }

        float RunAway(float dt)
        {
            float speed = Ways.RunFrom(_harm.AwayFrom, dt);
            if (Health.CalmsDown(dt))
            {
                Ways.BeginHere();
            }

            return speed;
        }

        // Keeps at what he passes the time with, and drops it when it cannot be done now. Returns whether he is at it: then he neither turns nor walks.
        bool KeepAtIt(bool free, float dt)
        {
            if (_habit == Habit.None)
            {
                return false;
            }

            if (Pastime.Step(free, dt))
            {
                GetUpFromTheBench();
                return false;
            }

            if (!Pastime.AtIt)
            {
                return false;
            }

            _body.Walk(0f, 1f);
            _moving = 0f;
            return true;
        }

        void GetUpFromTheBench()
        {
            SetHabit(Habit.None);
            _body.Feel(true);
            _legs.Step(transform.forward * 0.45f);
            Ways.BeginHere();
        }
    }
}
