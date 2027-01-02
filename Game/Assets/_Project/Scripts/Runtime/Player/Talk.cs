using Idukki.People;
using OpenWorld.Controls;
using OpenWorld.Core;
using OpenWorld.People;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>
    /// Speaking to people. On foot, whoever the player is standing in front of can be spoken to (the HUD shows the key); they answer
    /// with the next thing they have to say, shown as a subtitle for a few seconds.
    /// </summary>
    [RequireComponent(typeof(PlayerSession))]
    public sealed class Talk : MonoBehaviour
    {
        const float Within = 2.8f;
        const float ShownFor = 4.5f;

        PlayerSession _player;
        GameControls _controls;
        float _until;

        /// <summary>The person the player could speak to now, or null.</summary>
        public Person Near { get; private set; }

        /// <summary>What was last said, as said and what it means; empty when the subtitle has gone.</summary>
        public string Said { get; private set; } = "";
        public string Means { get; private set; } = "";
        public bool Speaking => Time.time < _until;

        /// <summary>He stands at the counter of a shop that sells him something: there the key buys.</summary>
        public bool AtCounter => _home && _home.At;
        HomeLife _home;
        Face _mouth; // whose mouth moves

        void Hush()
        {
            if (!_mouth)
            {
                return;
            }

            _mouth.Speaks = false;
            _mouth.Mood = 0f;
            _mouth = null;
        }

        void Awake()
        {
            _home = GetComponent<HomeLife>();
            _player = GetComponent<PlayerSession>();
            _controls = GameControls.Instance;
        }

        void Update()
        {
            if (_mouth && Time.time > _until - ShownFor + 0.6f + Said.Length * 0.065f)
            {
                _mouth.Speaks = false;
            }

            if (!Speaking && Said.Length > 0)
            {
                Said = "";
                Means = "";
                Hush();
            }
            Near = null;
            if (_player.Current != PlayerSession.Mode.OnFoot)
            {
                return;
            }

            Camera eye = Camera.main;
            Vector3 looking = eye ? eye.transform.forward : transform.forward;
            looking.y = 0f;
            looking.Normalize();
            float best = Within * Within;
            foreach (Person p in Person.All)
            {
                Vector3 to = p.transform.position - transform.position;
                to.y = 0f;
                float sqr = to.sqrMagnitude;
                if (sqr < best && Vector3.Dot(to.normalized, looking) > 0.15f)
                {
                    best = sqr;
                    Near = p;
                } // close, and more or less in front
            }
            if (Near && !AtCounter && !GameState.MenuOpen && _controls.Talk.WasPressedThisFrame())
            {
                Speak(Near);
            }
        }

        /// <summary>Somebody says something in particular to the player.</summary>
        public void Say(string said, string means)
        {
            Hush();
            Said = said;
            Means = means;
            _until = Time.time + ShownFor;
            GameLog.Say("talk", means);
        }

        /// <summary>Has someone say their next line to the player.</summary>
        public void Speak(Person person)
        {
            Hush();
            if (person.TryGetComponent(out Face face))
            {
                _mouth = face;
                face.Speaks = true;
                face.Mood = 0.7f;
            }
            (Said, Means) = person.Speak(Lines.For(person.Is));
            _until = Time.time + ShownFor;
        }
    }
}
