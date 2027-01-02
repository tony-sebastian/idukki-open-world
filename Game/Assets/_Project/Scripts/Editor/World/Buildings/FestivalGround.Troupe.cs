using System;
using System.Collections.Generic;
using System.Linq;
using Idukki.Editor.Art;
using Idukki.Life;
using Idukki.People;
using Idukki.Planning;
using OpenWorld.People;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class FestivalGround
    {
        sealed class Troupe
        {
            readonly WorldBuild _build;
            readonly string _town;
            readonly Run _road;
            readonly int _middle;
            readonly AudioClip _clip;
            readonly BeatList _beats;
            readonly float _walkClipSpeed;
            float _half;
            List<(Vector3 at, Vector3 out_)> _places;
            float _found;
            int _side;
            GameObject _all;
            Festival _festival;
            Vector3 _heart;
            int _voiceOf;
            Material _wood;
            Material _hide;
            Material _cord;
            Material _stick;
            Material _bronze;

            public Troupe(WorldBuild build, string town, Run road, int middle, AudioClip clip, BeatList beats, float walkClipSpeed)
            {
                _build = build;
                _town = town;
                _road = road;
                _middle = middle;
                _clip = clip;
                _beats = beats;
                _walkClipSpeed = walkClipSpeed;
            }

            public bool Run()
            {
                if (!FindRoom())
                {
                    return false;
                }
                MakeSound();
                StandDrummers();
                return StandListeners();
            }

            bool FindRoom()
            {
                // Where the troupe stands: nine metres of level, empty ground beside the road, as near to the middle as there is.
                _half = _road.Way.width * 0.5f;
                _places = new List<(Vector3 at, Vector3 out_)>();
                _found = 0f;
                _side = 0;
                float[] tries = Enumerable.Range(0, 27).Select(k => (k % 2 == 0 ? 1 : -1) * ((k + 1) / 2) * 4f).ToArray();
                foreach (float off in tries)
                {
                    foreach (int s in new[] { 1, -1 })
                    {
                        List<(Vector3, Vector3)> row = Row(_road, _middle, off, s, _half + 1.5f, 8);
                        if (row == null)
                        {
                            continue;
                        }

                        _places = row;
                        _found = off;
                        _side = s;
                        break;
                    }
                    if (_places.Count > 0)
                    {
                        break;
                    }
                }
                if (_places.Count == 0)
                {
                    Debug.Log($"IDUKKI_FESTIVAL no room at {_town}");
                    return false;
                }

                return true;
            }

            void MakeSound()
            {
                var ground = new GameObject("Festival " + _town);
                _all = new GameObject("All");
                _all.transform.SetParent(ground.transform, false);
                _festival = ground.AddComponent<Festival>();
                _heart = (_places[3].at + _places[4].at) * 0.5f;
                var voice = new GameObject("Melam");
                voice.transform.SetParent(_all.transform, false);
                voice.transform.position = _heart + Vector3.up * 1.2f;
                var sound = voice.AddComponent<AudioSource>();
                sound.clip = _clip;
                sound.loop = true;
                sound.playOnAwake = true;
                sound.spatialBlend = 1f;
                sound.minDistance = 7f;
                sound.maxDistance = 230f;
                sound.rolloffMode = AudioRolloffMode.Logarithmic;
                sound.dopplerLevel = 0f;
                sound.spread = 50f;
                sound.volume = 0.9f;
                sound.priority = 40;
                sound.outputAudioMixerGroup = Audio.AudioAssets.Group("SFX");
                _festival.Configure(_town, _all, sound, _beats.at, _beats.strength, _town == FirstTown);
            }

            void StandDrummers()
            {
                Strings(_build, _all.transform, _road, _middle, _found, _half);
                GameObject[] men = { Prefab("Man_Drummer"), Prefab("Man_Drummer_Old") };
                _voiceOf = 0;
                _wood = MaterialLibrary.Pbr("M_Chenda_Wood", "WoodDoor", 1f, Surfaces.Wood);
                _hide = MaterialLibrary.Plain("M_Chenda_Hide", new Color(0.72f, 0.64f, 0.50f), 0.35f);
                _cord = MaterialLibrary.Plain("M_Chenda_Cord", new Color(0.80f, 0.74f, 0.62f), 0.2f);
                _stick = MaterialLibrary.Plain("M_Chenda_Stick", new Color(0.62f, 0.44f, 0.26f), 0.4f);
                Material strap = MaterialLibrary.Plain("M_Chenda_Strap", new Color(0.62f, 0.08f, 0.07f), 0.1f);
                _bronze = MaterialLibrary.Plain("M_Ilathalam", new Color(0.62f, 0.45f, 0.20f), 0.72f, 1f);
                for (int i = 0; i < _places.Count; i++)
                {
                    // The leaders in the middle play every beat, those beside them the strong ones; cymbals at both ends.
                    bool cymbals = i == 0 || i == _places.Count - 1;
                    Person p = Stand(
                        men[i % 3 == 1 ? 1 : 0],
                        (cymbals ? "Cymbals " : "Chenda ") + (i + 1),
                        _places[i].at,
                        -_places[i].out_
                    );
                    p.transform.localScale = Vector3.one * (0.96f + 0.02f * ((i * 5) % 4));
                    Transform drum = cymbals ? null : Thing(p.transform, "Chenda/SM_Prop_Chenda", "Chenda");
                    Transform right = Thing(p.transform, cymbals ? "Ilathalam/SM_Prop_Ilathalam" : "Chenda/SM_Prop_Chenda_Stick", "Right");
                    Transform left = Thing(p.transform, cymbals ? "Ilathalam/SM_Prop_Ilathalam" : "Chenda/SM_Prop_Chenda_Stick", "Left");
                    bool leads = i is 3 or 4;
                    p.gameObject.AddComponent<Drummer>()
                        .Configure(
                            _festival,
                            drum,
                            right,
                            left,
                            1,
                            leads ? i % 2 : 0,
                            cymbals ? 0.5f
                                : leads ? 0f
                                : 0.35f,
                            strap
                        );
                }
            }

            bool StandListeners()
            {
                // Those who listen: across the road and beside the troupe.
                string[] looks =
                {
                    "Woman_SetMundu",
                    "Man_Old",
                    "Boy_School",
                    "Woman_Saree",
                    "Man_Young",
                    "Girl_School",
                    "Woman_Churidar",
                    "Man_Stout",
                    "Woman_Young",
                    "Man_Thin",
                    "Woman_Stout",
                    "Man_Mundu",
                };
                int came = 0;
                var rnd = new System.Random(_town.Length * 7919 + _town[0]);
                for (int k = 0; k < 26 && came < looks.Length; k++)
                {
                    StandListener(k, rnd, looks, ref came);
                }
                _all.SetActive(false);
                return true;
            }

            void StandListener(int k, System.Random rnd, string[] looks, ref int came)
            {
                bool across = k < 16;
                float off = across ? _found - 8f + k * 1.05f : _found + (k % 2 == 0 ? 1f : -1f) * (5.6f + (k - 16) / 2 * 0.95f);
                if (rnd.Next(4) == 0 || !Along(_road, _middle, off, out Vector2 p, out float h, out Vector2 way))
                {
                    return;
                }

                if (off < 0f)
                {
                    way = -way;
                }

                Vector2 o = new Vector2(way.y, -way.x) * (across ? -_side : _side);
                p += o * (_half + 1.0f + 0.7f * (float)rnd.NextDouble());
                if (!Floor(p, h, out Vector3 feet) || Mathf.Abs(feet.y - h) > 0.7f || !Clear(feet, 0.26f, 1.7f))
                {
                    return;
                }

                GameObject who = Prefab(looks[came]);
                if (!who)
                {
                    came++;
                    return;
                }
                Vector3 to = _heart - feet;
                to.y = 0f;
                Person one = Stand(who, "Listener " + ++came, feet, to);
                if (came % 5 == 2)
                {
                    one.SetHabit(Person.Habit.Phone);
                }
                else if (came % 5 == 4)
                {
                    one.SetHabit(Person.Habit.FoldArms);
                }

                Physics.SyncTransforms();
            }

            static GameObject Prefab(string look) =>
                AssetDatabase.LoadAssetAtPath<GameObject>($"{WorldBuild.Gen}/Characters/PF_Person_{look}.prefab");

            Person Stand(GameObject prefab, string name, Vector3 at, Vector3 faces)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.name = name;
                go.transform.SetParent(_all.transform, true);
                go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(faces));
                var p = go.GetComponent<Person>();
                p.Configure(Person.Role.Bystander, 40 + _voiceOf++, false, Vector3.zero, _walkClipSpeed);
                p.SetSeenWithin(90f);
                CharacterFactory.Pose(go, "Locomotion");
                return p;
            }

            Transform Thing(Transform by, string model, string name)
            {
                MeshFilter from = MaterialLibrary
                    .Load<GameObject>($"Assets/_Project/Art/Props/{model}.fbx")
                    .GetComponentInChildren<MeshFilter>();
                var go = new GameObject(name);
                go.transform.SetParent(by, false);
                go.transform.localPosition = new Vector3(0f, 0.8f, 0.4f);
                go.AddComponent<MeshFilter>().sharedMesh = from.sharedMesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = from.GetComponent<MeshRenderer>()
                    .sharedMaterials.Select(m =>
                        m.name.StartsWith("Wood", StringComparison.Ordinal) ? _wood
                        : m.name.StartsWith("Hide", StringComparison.Ordinal) ? _hide
                        : m.name.StartsWith("Cord", StringComparison.Ordinal) ? _cord
                        : m.name.StartsWith("Bronze", StringComparison.Ordinal) ? _bronze
                        : _stick
                    )
                    .ToArray();
                return go.transform;
            }
        }
    }
}
