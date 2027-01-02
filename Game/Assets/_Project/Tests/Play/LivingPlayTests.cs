using System.Collections;
using System.Linq;
using Idukki.Core;
using Idukki.Life;
using Idukki.Player;
using Idukki.UI;
using Idukki.World;
using NUnit.Framework;
using OpenWorld.Core;
using OpenWorld.People;
using OpenWorld.Player;
using OpenWorld.Rules.OnFoot;
using OpenWorld.Vehicles;
using OpenWorld.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Idukki.Tests.Play
{
    /// <summary>What makes the place alive: weather, people about their day, birds on the ground, clothes to buy, the driver's seat.</summary>
    public sealed partial class DrivingPlayTests
    {
        [UnityTest, Timeout(600000)]
        public IEnumerator PeopleWalkTheRoadsTalkAndSitOnTheBenches()
        {
            yield return OnFoot();
            _player.GetComponent<PlayerWalker>().Teleport(_startPosition + Vector3.up * 0.3f, _startRotation.eulerAngles.y);
            yield return Settled();
            Passersby.Instance.On = true;
            yield return TheyGoSomewhere();
            yield return SomebodySitsOnABench();
            yield return TheAutoDriversTalk();
            Passersby.Instance.On = false;
        }

        static IEnumerator TheyGoSomewhere()
        {
            yield return Until(() => Passersby.Instance.Count >= 5, 25f);
            Person[] walking = Passersby.Instance.People.ToArray();
            Assert.GreaterOrEqual(walking.Length, 5, "people on the road");
            Vector3[] from = walking.Select(p => p.transform.position).ToArray();
            yield return Seconds(8f);
            int moved = walking.Where((p, i) => p && (p.transform.position - from[i]).magnitude > 4f).Count();
            Assert.GreaterOrEqual(moved, walking.Length - 1, "they go somewhere");
            int women = walking.Count(p =>
                p
                && p.GetComponentsInChildren<SkinnedMeshRenderer>()
                    .Any(r => r.sharedMaterials.Any(m => m && (m.name.Contains("Woman") || m.name.Contains("Girl"))))
            );
            Debug.Log($"IDUKKI_PASSERSBY {walking.Length}, {women} of them women and girls");
        }

        IEnumerator SomebodySitsOnABench()
        {
            Person sits = Person
                .All.Where(p => p.Does is Person.Habit.Sit or Person.Habit.SitTalk)
                .OrderBy(p => (p.transform.position - _startPosition).sqrMagnitude)
                .FirstOrDefault();
            Assert.IsNotNull(sits, "somebody sits on a bench");
            sits.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Transform he = sits.transform;
            _player.GetComponent<PlayerWalker>().Teleport(he.position + he.forward * 7f + Vector3.up * 1.5f, 0f);
            yield return Settled();
            yield return Seconds(2f);
            Assert.IsTrue(sits.OnABench);
            Seat seat = Object.FindObjectsByType<Seat>().OrderBy(s => (s.transform.position - he.position).sqrMagnitude).First();
            float hips = sits.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Hips).position.y - seat.transform.position.y;
            Debug.Log($"IDUKKI_SEAT hips {hips:0.000} m over the seat");
            Vector3 front = he.position + he.TransformDirection(new Vector3(1.1f, 1.3f, 2.2f));
            yield return ShowMe("on_the_bench", front, he.position + Vector3.up * 0.7f);
            Vector3 side = he.position + he.TransformDirection(new Vector3(2.4f, 0.8f, 0.2f));
            yield return ShowMe("on_the_bench_side", side, he.position + Vector3.up * 0.6f);
            Assert.That(hips, Is.InRange(0.03f, 0.20f), "he sits on it");
        }

        // A picture only, where there are any near enough.
        IEnumerator TheAutoDriversTalk()
        {
            Person chats = Person.All.FirstOrDefault(p =>
                p.Does == Person.Habit.Chat && (p.transform.position - _player.transform.position).sqrMagnitude < 700f * 700f
            );
            if (!chats)
            {
                yield break;
            }

            Transform he = chats.transform;
            _player.GetComponent<PlayerWalker>().Teleport(he.position - he.right * 7f + Vector3.up * 0.5f, 0f);
            yield return Settled();
            yield return Seconds(2f);
            yield return ShowMe(
                "auto_drivers_talk",
                he.position + he.right * 3.5f + Vector3.up * 1.6f,
                he.position + he.forward * 0.5f + Vector3.up * 1.1f
            );
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator BirdsSettleAndTakeOffWhenHeComesNear()
        {
            yield return OnFoot();
            var walker = _player.GetComponent<PlayerWalker>();
            walker.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
            yield return Settled();
            var birds = Idukki.Nature.BirdLife.Instance;
            Transform down = null;
            for (int i = 0; i < 90 * FramesPerSecond && !down; i++)
            {
                yield return Frame();
                if (birds.OnTheGround > 0)
                {
                    down = birds.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "Legs");
                }
            }
            Assert.IsNotNull(down, "birds on the ground");
            Transform bird = down.parent;
            yield return ShowMe("birds_settled", bird.position + new Vector3(2.2f, 0.9f, 1.4f), bird.position);
            int before = birds.TakenOff;
            Vector3 at = bird.position;
            walker.Teleport(at + new Vector3(4f, 1.5f, 0f), 0f);
            yield return Seconds(2f);
            Assert.Greater(birds.TakenOff, before, "they fly off");
            if (bird)
            {
                Assert.Greater(bird.position.y, at.y + 1f, "and up");
            }
        }

        [UnityTest]
        public IEnumerator InAMunduAtTheAnkleHeRunsSlowerAndHisKeyFoldsItWhereHeStands()
        {
            yield return OnFoot();
            yield return Settled();
            var walker = _player.GetComponent<PlayerWalker>();
            var worn = Object.FindAnyObjectByType<PlayerBody>().GetComponent<Idukki.People.Mundu>();
            worn.Wear(false);
            Hold(Key.W, Key.LeftShift);
            yield return Seconds(1.5f);
            Assert.IsFalse(worn.Folded, "nothing folds it but his key");
            Assert.AreEqual(Idukki.Rules.Dress.Wearing.RunsAtTheAnkle, walker.Freely, 1e-3f);
            Hold(Key.W, Key.LeftShift, Key.G);
            yield return Seconds(0.8f);
            Hold(Key.W, Key.LeftShift);
            Assert.AreEqual(0f, walker.Freely, "he stands for it");
            Assert.IsTrue(worn.Folded);
            yield return Seconds(1.6f);
            Hold();
            Assert.AreEqual(1f, walker.Freely, "and then he runs as fast as he can");
        }

        [UnityTest]
        public IEnumerator HisKeysTakeHisShirtAndMunduOffAndPutThemOn()
        {
            yield return OnFoot();
            yield return Settled();
            var walker = _player.GetComponent<PlayerWalker>();

            // Clothes are changed standing or at a walk: he has to be standing quietly, where he got down from the jeep.
            int quiet = 0;
            for (int i = 0; i < 10 * FramesPerSecond && quiet < FramesPerSecond; i++)
            {
                quiet = walker.Grounded && walker.Now == Doing.Walking ? quiet + 1 : 0;
                yield return Frame();
            }

            Assert.AreEqual(FramesPerSecond, quiet, "he stands quietly; he is " + walker.Now);
            Idukki.People.Mundu worn = Object.FindAnyObjectByType<PlayerBody>().GetComponent<Idukki.People.Mundu>();
            Assert.IsNotNull(worn, "the player's own clothes");
            worn.Have(true, true);
            worn.Wear(false);

            yield return Tap(Key.H);
            Assert.IsFalse(worn.HasShirt, "H takes the shirt off; he is " + walker.Now);
            yield return Tap(Key.J);
            Assert.IsFalse(worn.HasMundu, "J takes the mundu off; he is " + walker.Now);

            yield return Tap(Key.H);
            Assert.IsTrue(worn.HasShirt, "H puts the shirt on again; he is " + walker.Now);
            yield return Tap(Key.J);
            Assert.IsTrue(worn.HasMundu, "J puts the mundu on again; he is " + walker.Now);
            Assert.IsFalse(worn.Folded, "let down, as he goes about");

            yield return Tap(Key.G);
            Assert.IsTrue(worn.Folded, "G folds it up; he is " + walker.Now);
            yield return Tap(Key.G);
            Assert.IsFalse(worn.Folded, "and lets it down");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator HeBuysClothesAndWearsThem()
        {
            yield return OnFoot();
            yield return Settled();
            Shop shop = Shop
                .All.Where(s => s.Trade == "Textiles")
                .OrderBy(s => (s.transform.position - _startPosition).sqrMagnitude)
                .FirstOrDefault();
            if (!shop)
            {
                Assert.Ignore("no textile shop in the squares round the start");
            }

            var walker = _player.GetComponent<PlayerWalker>();
            var life = _player.GetComponent<HomeLife>();
            var clothes = _player.GetComponent<Wardrobe>();
            int had = SaveGame.Current.Money;
            walker.Teleport(shop.Stand.position + Vector3.up * 0.1f, shop.Stand.eulerAngles.y);
            yield return Seconds(1f);
            Assert.AreEqual("New clothes", life.Offer);
            yield return Tap(Key.E);
            Assert.IsTrue(DressShop.Instance.Open);
            Assert.IsTrue(GameState.MenuOpen);
            clothes.Show(2);
            yield return Seconds(0.3f);
            yield return ScreenLook(DressShop.Instance.GetComponent<UIDocument>(), "dress_shop");
            Material tried = clothes.All[2].Cloth;
            Assert.IsTrue(
                Object.FindAnyObjectByType<PlayerBody>().GetComponentsInChildren<SkinnedMeshRenderer>().Any(r => r.sharedMaterial == tried),
                "seen on him"
            );
            yield return Tap(Key.Escape);
            Assert.IsFalse(DressShop.Instance.Open);
            Assert.IsFalse(GameState.MenuOpen, "and the pause menu does not open");
            Assert.AreEqual(0, clothes.On, "not bought, not worn");
            Assert.IsTrue(clothes.Wear(3));
            Assert.AreEqual(had - clothes.All[3].Price, SaveGame.Current.Money);
            Assert.AreEqual(3, clothes.Mine());
            Assert.IsTrue(clothes.Wear(0));
            Assert.IsTrue(clothes.Owns(3), "his for good");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator FromTheDriversSeatTheMirrorsShowTheRoadBehindAndTheGaugesRead()
        {
            var follow = Camera.main.GetComponent<OpenWorld.Cameras.FollowCamera>();
            follow.SetView(OpenWorld.Cameras.FollowCamera.View.Driver);
            yield return Seconds(1.5f);
            Mirror[] mirrors = _vehicle.GetComponentsInChildren<Mirror>();
            Assert.AreEqual(3, mirrors.Length);
            Assert.IsTrue(mirrors.All(m => m.Shows), "they show what is behind");
            Dial[] dials = _vehicle.GetComponentsInChildren<Dial>();
            Assert.IsTrue(dials.Any(d => d.Shows == Dial.Reading.Fuel) && dials.Any(d => d.Shows == Dial.Reading.Heat));
            Vector3 eye = _vehicle.transform.TransformPoint(_vehicle.GetComponent<VehicleCabin>().DriverEye);
            yield return ShowMe("drivers_seat", eye, eye + _vehicle.transform.TransformDirection(new Vector3(0f, -0.28f, 1f)) * 3f);
            float fuel = _vehicle.Fuel;
            Hold(Key.W);
            yield return Seconds(6f);
            Hold();
            Assert.Less(_vehicle.Fuel, fuel);
            Assert.Greater(_vehicle.Heat, 0.02f);
            Assert.Greater(_vehicle.Fuel, fuel - 0.01f, "a tank lasts");
            follow.SetView(OpenWorld.Cameras.FollowCamera.View.Chase);
            yield return Seconds(0.3f);
            Assert.IsFalse(mirrors.Any(m => m.Shows), "nobody looks into them: they cost nothing");
            Hold(Key.Space);
            yield return Seconds(3f);
            Hold();
            yield return ShowMe(
                "hands_on_the_wheel",
                _vehicle.transform.TransformPoint(new Vector3(1.5f, 1.15f, 1.1f)),
                _vehicle.transform.TransformPoint(new Vector3(0.36f, 0.6f, 0.15f))
            );
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator HeClimbsInAndOutAndSeesHisOwnBody()
        {
            Assert.IsTrue(_player.GetOut());
            yield return Frame();
            var body = Object.FindAnyObjectByType<PlayerBody>();
            Assert.IsTrue(body.Climbing, "he takes a moment to get out");
            yield return Seconds(0.25f);
            yield return ShowMe(
                "getting_out",
                _vehicle.transform.TransformPoint(new Vector3(4.2f, 1.6f, 1.4f)),
                _vehicle.transform.TransformPoint(new Vector3(0.8f, 0.8f, -0.2f))
            );
            yield return Seconds(1f);
            Assert.IsFalse(body.Climbing);
            Vector3 off = body.transform.position - _player.transform.position;
            off.y = 0f;
            Assert.Less(off.magnitude, 0.05f);
            var view = Camera.main.GetComponent<OpenWorld.Cameras.OnFootCamera>();
            view.ThirdPerson = false;
            yield return Seconds(0.6f);
            Assert.IsTrue(body.SeenFromInside);
            Vector3 eye = Camera.main.transform.position;
            yield return ShowMe("own_body", eye, eye + _player.transform.forward * 0.55f + Vector3.down * 1f);
            yield return ShowMe("own_view_ahead", eye, eye + _player.transform.forward);
            view.ThirdPerson = true;
            yield return Seconds(0.3f);
            Assert.IsTrue(_player.GetIn());
            yield return Seconds(1.2f);
            Assert.IsFalse(body.Climbing);
            Assert.Greater(body.Holding, 0.9f, "hands on the wheel");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheScreenShowsTheVehiclesDamageAndMalayalamLetters()
        {
            var hud = Object.FindAnyObjectByType<Hud>();
            yield return Seconds(0.3f);
            VisualElement engine = hud.Root.Q("engine");
            Assert.AreEqual(DisplayStyle.None, engine.resolvedStyle.display, "whole: nothing to show");
            var damage = _vehicle.GetComponent<VehicleDamage>();
            damage.Hit(_vehicle.transform.TransformPoint(new Vector3(0f, 0.3f, 1.6f)), -_vehicle.transform.forward, 12f);
            yield return Seconds(0.3f);
            Assert.AreEqual(DisplayStyle.Flex, engine.resolvedStyle.display);
            Debug.Log($"IDUKKI_ENGINE_HUD {hud.Root.Q<Label>("engine-text").text} at {damage.Health:0}");
            _player.GetComponent<Talk>().Say("Sookshichu ponam, valavu kooduthala.", "Go carefully, there are many bends.");
            yield return Seconds(0.3f);
            StringAssert.Contains("സൂക്ഷിച്ച്", hud.Root.Q<Label>("said").text);
            yield return ScreenLook(hud.GetComponent<UIDocument>(), "hud_malayalam");
            damage.Repair();
        }
    }
}
