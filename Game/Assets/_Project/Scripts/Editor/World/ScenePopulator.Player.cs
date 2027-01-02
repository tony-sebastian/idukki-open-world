using System.Linq;
using Idukki.Editor.Art;
using Idukki.Player;
using OpenWorld.Cameras;
using OpenWorld.Player;
using OpenWorld.Vehicles;
using UnityEditor;
using UnityEngine;
using StringComparison = System.StringComparison;

namespace Idukki.Editor.World
{
    public static partial class ScenePopulator
    {
        /// <summary>The body everyone sees: seated at the wheel to begin with (posed here so that edit-mode previews show a driver).</summary>
        static void CreatePlayerBody(
            GameObject human,
            CharacterFactory.Gait gait,
            GameObject jeep,
            PlayerSession session,
            GameObject camera
        )
        {
            var person = (GameObject)PrefabUtility.InstantiatePrefab(human);
            person.name = "Player Body";
            Vector3 seat = jeep.transform.TransformPoint(jeep.GetComponent<VehicleCabin>().BodySeat);
            person.transform.SetPositionAndRotation(seat, jeep.transform.rotation);
            ClothFactory.Dress(person); // while he stands: measured on a seat his whole shirt was held fast (P-0134)
            CharacterFactory.Pose(person, "Drive");
            var body = person.AddComponent<PlayerBody>();
            body.Configure(
                session,
                session.GetComponent<PlayerWalker>(),
                camera.GetComponent<FollowCamera>(),
                camera.GetComponent<OnFootCamera>(),
                gait.Walk,
                gait.Run
            );
            person.AddComponent<OpenWorld.People.Face>();
            session.GetComponent<PlayerWalker>().SeeFrom(person.GetComponent<OpenWorld.People.BodyBuild>().Eyes);
            if (person.TryGetComponent(out Idukki.People.Mundu mundu))
            {
                mundu.gameObject.AddComponent<HisClothes>().BelongTo(session.GetComponent<PlayerWalker>());
            }

            session
                .gameObject.AddComponent<Wardrobe>()
                .Configure(
                    PeopleFactory.Outfits(Gen, person),
                    person
                        .GetComponentsInChildren<SkinnedMeshRenderer>(true)
                        .Where(r => r.name.StartsWith("Clothes", StringComparison.Ordinal))
                        .ToArray()
                );
            GiveTheUrumi(session, body);
        }

        static void GiveTheUrumi(PlayerSession session, PlayerBody body)
        {
            Material steel = MaterialLibrary.Plain("M_Urumi_Steel", new Color(0.72f, 0.74f, 0.76f), 0.86f, 1f);
            Material grip = MaterialLibrary.Plain("M_Urumi_Grip", new Color(0.30f, 0.11f, 0.05f), 0.35f);
            Material flesh = MaterialLibrary.Plain("M_Gore_Flesh", new Color(0.30f, 0.015f, 0.015f), 0.80f);
            steel.SetFloat("_Cull", 0f);
            Material stain = MaterialLibrary.Character(
                "M_Gore_Stain",
                MaterialLibrary.Load<Texture2D>("Assets/_Project/Art/Effects/T_FX_BloodStain.png"),
                null,
                0.85f,
                true
            );
            session
                .gameObject.AddComponent<Idukki.Combat.Urumi>()
                .Configure(
                    session,
                    session.GetComponent<PlayerWalker>(),
                    body,
                    steel,
                    grip,
                    MaterialLibrary.Save(VehicleEffects.Sheen(), "M_Urumi_Sheen"),
                    VehicleEffects.Blood(Gen),
                    stain,
                    flesh
                );
        }
    }
}
