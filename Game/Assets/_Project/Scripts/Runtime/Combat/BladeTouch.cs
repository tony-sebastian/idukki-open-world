using System.Collections.Generic;
using Idukki.Audio;
using Idukki.Core;
using Idukki.People;
using Idukki.Rules.Combat;
using Idukki.Rules.People;
using UnityEngine;

namespace Idukki.Combat
{
    /// <summary>
    /// What the blade of the urumi meets: people, the ground, walls, vehicles and trees; and the sound of it. Whom it may cut is a rule
    /// (Rules/Combat/Edge); everybody else within reach, a child always, it only slides off.
    /// </summary>
    public sealed class BladeTouch
    {
        const float Within = 3.2f;
        const float ChestHigh = 1.15f;
        const float ClashFrom = 7f;
        const float SingsFrom = 11f;
        const int FloorEvery = 4;

        static readonly Vector3 Low = Vector3.up * 0.25f;
        static readonly Vector3 High = Vector3.up * 1.6f;
        static readonly RaycastHit[] Under = new RaycastHit[8];

        readonly SteelRibbon _blade;
        readonly Transform _man;
        readonly Vector3[] _before = new Vector3[SteelRibbon.Nodes];
        readonly List<Person> _near = new List<Person>();
        readonly Dictionary<Person, float> _cutAt = new Dictionary<Person, float>();
        readonly HashSet<Person> _headMet = new HashSet<Person>();
        float _clashed;
        float _sang;
        float _tipBefore;

        public BladeTouch(SteelRibbon blade, Transform man)
        {
            _blade = blade;
            _man = man;
        }

        /// <summary>A new stroke: whoever the last one cut can be cut again.</summary>
        public void NewStroke()
        {
            _cutAt.Clear();
            _headMet.Clear();
        }

        /// <summary>The ground is taken to be level with his feet, before the first look.</summary>
        public void LevelGround()
        {
            for (int i = 0; i < SteelRibbon.Nodes; i++)
            {
                _blade.Ground[i] = _man.position.y;
            }
        }

        /// <summary>Everybody within reach is something the blade meets. Said before it moves.</summary>
        public void People(int stroke)
        {
            _near.Clear();
            foreach (Person p in Person.All)
            {
                if (p && !p.Dead && Vector3.Distance(p.transform.position, _man.position) <= Within)
                {
                    Meet(p, stroke);
                }
            }
        }

        /// <summary>The ground under the blade, felt at every fourth node and even between.</summary>
        public void Floor()
        {
            const int Last = SteelRibbon.Nodes - 1;
            for (int a = 0; a < Last; a += FloorEvery)
            {
                int b = Mathf.Min(a + FloorEvery, Last);
                if (a == 0)
                {
                    _blade.Ground[a] = Height(_blade.At[a].ToEngine());
                }

                _blade.Ground[b] = Height(_blade.At[b].ToEngine());
                for (int i = a + 1; i < b; i++)
                {
                    _blade.Ground[i] = Mathf.Lerp(_blade.Ground[a], _blade.Ground[b], (i - a) / (float)(b - a));
                }
            }

            for (int i = 0; i < SteelRibbon.Nodes; i++)
            {
                _before[i] = _blade.At[i].ToEngine();
            }
        }

        /// <summary>Whoever the steel met in its last move, by the number it knows him by; null when he cannot be cut any more.</summary>
        public Person Cut(BladeHit hit)
        {
            Person p = _near[hit.Man];
            if (!p || p.Dead || p.IsChild)
            {
                return null;
            }

            _cutAt[p] = Time.time;
            if (Strike.IsAbove(hit.Part))
            {
                _headMet.Add(p);
            }

            EffectSounds.Play("Cut", hit.At.ToEngine(), 1f, 3f, 0.1f);
            return p;
        }

        /// <summary>Walls, vehicles, trees: what a node would pass through stops it, and steel rings on it.</summary>
        public void Clash(bool strikes)
        {
            if (!strikes && _blade.TipSpeed < 1.5f)
            {
                return;
            }

            for (int i = 4; i < SteelRibbon.Nodes; i += 2)
            {
                Vector3 go = _blade.At[i].ToEngine() - _before[i];
                float far = go.magnitude;
                if (
                    far < 0.004f
                    || !Physics.Raycast(_before[i], go / far, out RaycastHit hit, far, ~0, QueryTriggerInteraction.Ignore)
                    || IsSomebody(hit.collider)
                )
                {
                    continue;
                }

                float speed = _blade.Velocity[i].Length();
                _blade.Strike(i, (hit.point + hit.normal * 0.006f).ToRule(), hit.normal.ToRule());
                if (speed <= ClashFrom || Time.time - _clashed <= 0.15f)
                {
                    continue;
                }

                _clashed = Time.time;
                EffectSounds.Play("Steel", hit.point, Mathf.InverseLerp(ClashFrom, 30f, speed) * 0.7f + 0.2f, 3f, 0.12f);
            }
        }

        /// <summary>The blade is heard when it goes fastest: once a stroke, once a turn of the whirl.</summary>
        public void Sing()
        {
            float tip = _blade.TipSpeed;
            bool fastest = tip > SingsFrom && tip < _tipBefore;
            _tipBefore = tip;
            if (!fastest || Time.time - _sang <= 0.24f)
            {
                return;
            }

            _sang = Time.time;
            EffectSounds.Play("Whoosh", _blade.At[SteelRibbon.Nodes - 1].ToEngine(), Mathf.InverseLerp(6f, 32f, tip), 3f, 0.14f);
        }

        void Meet(Person p, int stroke)
        {
            Vector3 at = p.transform.position;
            bool cutBefore = _cutAt.TryGetValue(p, out float when);
            bool cuts = Edge.MayCut(stroke, p.IsChild, cutBefore ? Time.time - when : null, Behind(at));
            bool forTheHead = Edge.GoesOnToTheHead(stroke, p.IsChild, cutBefore, _headMet.Contains(p));
            if (cutBefore && !cuts && !forTheHead)
            {
                return; // the steel has gone through him already
            }

            _near.Add(p);
            int man = cuts || forTheHead ? _near.Count - 1 : -1;
            if (p.Shape != null)
            {
                p.Shape.AddTo(_blade.Posts, man, cutBefore && !cuts);
            }
            else
            {
                _blade.Posts.Add(
                    new BladePost
                    {
                        A = (at + Low).ToRule(),
                        B = (at + High).ToRule(),
                        A0 = (at + Low).ToRule(),
                        B0 = (at + High).ToRule(),
                        Radius = 0.21f,
                        Man = man,
                        Part = BodyPart.Chest,
                    }
                );
            }
        }

        // Nobody is cut through a wall.
        bool Behind(Vector3 him)
        {
            Vector3 centre = _man.position + Vector3.up * ChestHigh;
            Vector3 to = him + Vector3.up * ChestHigh - centre;
            if (to.magnitude <= 0.5f)
            {
                return false;
            }

            return Physics.Raycast(centre, to.normalized, out RaycastHit wall, to.magnitude - 0.3f, ~0, QueryTriggerInteraction.Ignore)
                && !IsSomebody(wall.collider);
        }

        bool IsSomebody(Collider c) => c is CharacterController || c.GetComponentInParent<Person>() || c.transform.IsChildOf(_man);

        float Height(Vector3 p)
        {
            float feet = _man.position.y;
            float best = feet - 3f;
            var from = new Vector3(p.x, Mathf.Max(p.y, feet) + 0.35f, p.z);
            int n = Physics.RaycastNonAlloc(from, Vector3.down, Under, 3f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (Under[i].point.y > best && !IsSomebody(Under[i].collider))
                {
                    best = Under[i].point.y;
                }
            }

            return best;
        }
    }
}
