using System.Collections.Generic;
using System.Linq;
using Idukki.Editor.Art;
using Idukki.Planning;
using OpenWorld.People;
using UnityEditor;
using UnityEngine;
using StringComparison = System.StringComparison;

namespace Idukki.Editor.World
{
    public static partial class PeopleFactory
    {
        sealed partial class Population
        {
            void PlaceShopkeepers()
            {
                List<GameObject> menOf = _keepersOf.Where(p => p.name.Contains("Man_") && !p.name.Contains("Woman_")).ToList();
                // Somebody in every open shop, behind the counter or beside the barber's chair.
                _keepers = 0;
                foreach (
                    Idukki.World.Shop shop in Object
                        .FindObjectsByType<Idukki.World.Shop>()
                        .OrderBy(x => x.transform.position.x)
                        .ThenBy(x => x.transform.position.z)
                )
                {
                    if (shop.gameObject.scene != _root.gameObject.scene)
                    {
                        continue;
                    }

                    Place(
                        $"Shopkeeper {++_keepers} ({shop.Trade})",
                        Person.Role.Shopkeeper,
                        shop.Trade is "Barber shop" or "Fish stall" or "Auto works" or "Cycle works" ? menOf : _keepersOf,
                        shop.Keeper.position,
                        shop.Keeper.eulerAngles.y,
                        false,
                        Vector3.zero,
                        38f
                    );
                }
            }

            void PlaceSitters()
            {
                // Some of the benches are taken: tea shops and the reading room by men mostly, the bus shelter by anybody. Who sits talks, if there is somebody
                // beside him.
                int sitting = 0;
                OpenWorld.World.Seat before = null;
                Person beforeHim = null;
                List<GameObject> old = _abroad.Concat(_atHome).Where(p => p.name.Contains("Man_") && !p.name.Contains("Woman_")).ToList();
                List<GameObject> any = _abroad.Where(p => !p.name.Contains("Boy_") && !p.name.Contains("Girl_")).ToList();
                foreach (
                    OpenWorld.World.Seat seat in Object
                        .FindObjectsByType<OpenWorld.World.Seat>()
                        .OrderBy(x => x.transform.position.x)
                        .ThenBy(x => x.transform.position.z)
                )
                {
                    PlaceSitter(seat, ref sitting, any, old, ref before, ref beforeHim);
                }
            }

            void PlaceSitter(
                OpenWorld.World.Seat seat,
                ref int sitting,
                List<GameObject> any,
                List<GameObject> old,
                ref OpenWorld.World.Seat before,
                ref Person beforeHim
            )
            {
                if (seat.gameObject.scene != _root.gameObject.scene || sitting >= 8)
                {
                    return;
                }

                int dice = Mathf.Abs(
                    Mathf.RoundToInt(seat.transform.position.x * 13f) * 31 + Mathf.RoundToInt(seat.transform.position.z * 13f) * 17
                );
                if (dice % 100 >= 48)
                {
                    return;
                }

                Transform s = seat.transform;
                string by = s.parent.name;
                Place(
                    $"Sitting {++sitting}",
                    Person.Role.Bystander,
                    by.Contains("Shed") ? any : old,
                    s.position,
                    s.eulerAngles.y,
                    false,
                    Vector3.zero,
                    70f
                );
                Transform him = _root.GetChild(_root.childCount - 1);
                float hisSize = him.GetComponent<Animator>().humanScale;
                him.position =
                    s.position
                    + Vector3.down * (OpenWorld.Rules.People.Sitting.FeetUnderSeat(hisSize) * him.localScale.y)
                    + s.forward * SitsForward;
                Person who = him.GetComponent<Person>();
                if (him.TryGetComponent(out FootPlacement feet))
                {
                    feet.StayOnTheSeat();
                }

                Debug.Log(
                    $"IDUKKI_SIT {him.name}: size {hisSize:0.000}, feet {OpenWorld.Rules.People.Sitting.FeetUnderSeat(hisSize):0.000} m under the seat"
                );
                bool pair = before && (before.transform.position - s.position).sqrMagnitude < 1.8f * 1.8f;
                who.SetHabit(pair ? Person.Habit.SitTalk : Person.Habit.Sit);
                if (pair && dice % 2 == 0)
                {
                    beforeHim.SetHabit(Person.Habit.SitTalk);
                }

                CharacterFactory.Pose(him.gameObject, "Sit");
                before = seat;
                beforeHim = who;
            }

            int PlaceNeighbours()
            {
                // People at home, in front of their houses; and in a bazaar people in the road before the shops.
                int home = 0;
                int street = 0;
                foreach (Site site in _sites)
                {
                    PlaceNeighbour(site, ref street, ref home);
                }
                Debug.Log($"IDUKKI_PEOPLE {_count} people, {_prefabs.Count} looks, {_keepers} shopkeepers");
                return _count;
            }

            void PlaceNeighbour(Site site, ref int street, ref int home)
            {
                if (site.Home.HasValue || site.Landmark != null || site.Seed % 5 != 0)
                {
                    return;
                }

                if (site.Shop ? street >= 8 : home >= 8)
                {
                    return;
                }

                var turn = Quaternion.Euler(0f, site.Yaw, 0f);
                Vector3 middle = new Vector3(site.P.x, site.PadHeight, site.P.y);
                Vector3 spot =
                    middle
                    + turn
                        * (
                            site.Shop
                                ? new Vector3(site.Width * 0.38f, 0f, site.Depth * 0.5f + 2.7f)
                                : new Vector3(site.Width * 0.30f, 0f, site.Depth * 0.5f + 4.6f)
                        );
                Vector3 feet = Grounded(spot);
                if (
                    Mathf.Abs(feet.y - site.PadHeight) > 0.8f
                    || System.Linq.Enumerable.Any(Physics.OverlapCapsule(feet + Vector3.up * 0.6f, feet + Vector3.up * 1.5f, 0.24f), c =>
                        !(c is TerrainCollider)
                    )
                )
                {
                    return;
                }

                Place(
                    site.Shop ? "Shopper" : "At home",
                    Person.Role.Bystander,
                    site.Shop ? _abroad : _atHome,
                    spot,
                    site.Yaw + (site.Seed % 120) - 60f,
                    false,
                    Vector3.zero
                );
                if (site.Shop)
                {
                    street++;
                }
                else if (home++ % 3 == 1)
                {
                    // The yard is swept, with the long broom.
                    GiveABroom();
                }
            }

            void GiveABroom()
            {
                Transform one = _root.GetChild(_root.childCount - 1);
                one.GetComponent<Person>().SetHabit(Person.Habit.Sweep);
                MeshFilter broom = MaterialLibrary
                    .Load<GameObject>("Assets/_Project/Art/Props/Broom/SM_Prop_Broom.fbx")
                    .GetComponentInChildren<MeshFilter>();
                var held = new GameObject("Broom");
                held.transform.SetParent(one, false);
                held.transform.localPosition = new Vector3(0.2f, 0.85f, 0.4f);
                held.AddComponent<MeshFilter>().sharedMesh = broom.sharedMesh;
                held.AddComponent<MeshRenderer>().sharedMaterials = broom
                    .GetComponent<MeshRenderer>()
                    .sharedMaterials.Select(m =>
                        m.name.StartsWith("Stick", StringComparison.Ordinal)
                            ? MaterialLibrary.Plain("M_Broom_Stick", new Color(0.42f, 0.33f, 0.17f), 0.35f)
                        : m.name.StartsWith("Ribs", StringComparison.Ordinal)
                            ? MaterialLibrary.Plain("M_Broom_Ribs", new Color(0.30f, 0.21f, 0.11f), 0.2f)
                        : MaterialLibrary.Plain("M_Broom_Binding", new Color(0.05f, 0.10f, 0.22f), 0.3f)
                    )
                    .ToArray();
                held.AddComponent<Broom>().Configure(one.GetComponent<Animator>(), one.GetComponent<Person>());
            }
        }
    }
}
