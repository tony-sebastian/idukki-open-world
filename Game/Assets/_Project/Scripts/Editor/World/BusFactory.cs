using System.Collections.Generic;
using System.Linq;
using Idukki.People;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// The private bus of the hills (Tools/blender/make_bus.py): the same vehicle code as the jeep, with the weight, engine and gears of a bus, its places to
    /// sit, and a board that says where it goes.
    /// Model axes as they arrive: x right, y up, z forward once turned round; the origin is on the ground midway between the axles.
    /// </summary>
    public static partial class BusFactory
    {
        static readonly int[] BackWheels = { 2, 3 };

        const string Dir = "Assets/_Project/Art/Vehicles/Bus/";
        const float Radius = 0.47f;
        const float HalfTrack = 1.03f;
        const float HalfBase = 2.20f;
        const float Ride = 0.90f;
        const float Travel = 0.24f;
        const float Floor = 0.98f;
        private static readonly int[] steered = new[] { 0, 1 };

        /// <summary>Where the passengers sit, on the cushion, in the prefab's space: two rows of benches with a gangway.</summary>
        static IEnumerable<Vector3> Places()
        {
            for (int row = 0; row < 7; row++)
            {
                foreach (float x in new[] { -0.98f, -0.56f, 0.34f, 0.92f })
                {
                    yield return new Vector3(x, Floor + 0.46f - Ride, -3.0f + row * 0.74f);
                }
            }
        }

        public static GameObject Create(string gen, string name, Color paint, Color band, Color stripe, string board) =>
            new BusWork(gen, name, paint, band, stripe, board).Run();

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
