using System.Collections.Generic;
using System.Linq;
using Idukki.People;
using OpenWorld.People;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// The two state buses, Minnal and Super Fast (Tools/threejs/models/state_bus.js, brought over by Tools/blender/bring_glb.py): the same vehicle code as the
    /// jeep, with the weight, engine and gears of such a bus, its seats, a door that opens at the stops and a board that says where it goes. They carry no
    /// name or badge of a real company.
    /// Model axes as they arrive: x right, y up, z forward once turned round; the origin is on the ground midway between the axles. The numbers are those of
    /// the .json that the model's script writes.
    /// </summary>
    public static partial class BusFactory
    {
        const string Dir = "Assets/_Project/Art/Vehicles/StateBus/";
        const float Radius = 0.51f;
        const float HalfTrackFront = 1.08f;
        const float HalfTrackBack = 1.06f;
        const float HalfBase = 2.825f;
        const float Ride = 0.95f;
        const float Travel = 0.24f;
        const float Floor = 1.03f;
        const float Cushion = 1.48f;

        /// <summary>From the middle between the axles to its nose, and half its width.</summary>
        public const float Nose = 4.95f;
        public const float HalfWidth = 1.27f;

        static readonly int[] BackWheels = { 2, 3 };
        static readonly int[] Steered = { 0, 1 };

        /// <summary>What the two differ in.</summary>
        public sealed class Kind
        {
            public string Name { get; set; }
            public Color Paint { get; set; }
            public Color Seat { get; set; }
            public Color Rim { get; set; }

            /// <summary>Where it goes: one of the pictures in Boards.</summary>
            public string To { get; set; }
        }

        public static Kind Minnal { get; } =
            new Kind
            {
                Name = "Minnal",
                Paint = new Color(0.957f, 0.953f, 0.937f),
                Seat = new Color(0.15f, 0.23f, 0.46f),
                Rim = new Color(0.333f, 0.345f, 0.361f),
                To = "Kunnimanikkavu",
            };

        public static Kind SuperFast { get; } =
            new Kind
            {
                Name = "SuperFast",
                Paint = new Color(0.949f, 0.839f, 0.235f),
                Seat = new Color(0.478f, 0.165f, 0.133f),
                Rim = new Color(0.851f, 0.725f, 0.173f),
                To = "Vadakkumala",
            };

        /// <summary>Where the passengers sit, on the cushion, in the prefab's space: eleven rows of two and two, the first without the door's side.</summary>
        static IEnumerable<Vector3> Places()
        {
            for (int row = 0; row < 11; row++)
            {
                foreach (float x in new[] { 0.98f, 0.53f, -0.53f, -0.98f })
                {
                    if (row > 0 || x > 0f)
                    {
                        yield return new Vector3(x, Cushion - Ride, 2.855f - row * 0.76f);
                    }
                }
            }
        }

        public static GameObject Create(string gen, Kind kind) => new BusWork(gen, kind).Run();

        /// <summary>Seats some people in a bus that is on the road: more by the windows than on the gangway.</summary>
        public static void Fill(Transform bus, string gen, int many, int seed)
        {
            string[] folk =
            {
                "Woman_Saree",
                "Man_Mundu",
                "Woman_Churidar",
                "Man_Young",
                "Man_Stout",
                "Woman_SetMundu",
                "Woman_Stout",
                "Man_Thin",
            };
            var dice = new System.Random(seed);
            Vector3[] places = Places().OrderBy(p => dice.Next(100) + (Mathf.Abs(p.x) > 0.8f ? 0 : 60)).Take(many).ToArray();
            for (int i = 0; i < places.Length; i++)
            {
                var person = AssetDatabase.LoadAssetAtPath<GameObject>(
                    $"{gen}/Characters/PF_Person_{folk[(i + seed) % folk.Length]}.prefab"
                );
                if (!person)
                {
                    continue;
                }

                var who = (GameObject)Object.Instantiate(person);
                who.name = "Passenger " + (i + 1);
                SimplerFarOff.Let(who, SimplerFarOff.InAVehicle);
                SimplerFarOff.WithoutInnerwear(who);
                foreach (
                    System.Type extra in new[]
                    {
                        typeof(VillageMundu),
                        typeof(Person),
                        typeof(FootPlacement),
                        typeof(CapsuleCollider),
                        typeof(Rigidbody),
                        typeof(Face),
                    }
                )
                {
                    Component c = who.GetComponent(extra);
                    if (c)
                    {
                        Object.DestroyImmediate(c);
                    }
                }
                who.transform.SetParent(bus, false);
                who.transform.localPosition = places[i];
                who.AddComponent<SeatedPassenger>().Configure(i);
                foreach (Renderer r in who.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
        }
    }
}
