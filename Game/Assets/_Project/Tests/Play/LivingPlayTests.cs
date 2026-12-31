using System.Collections;
using System.Linq;
using Idukki.Core;
using Idukki.People;
using Idukki.Player;
using Idukki.Rules.OnFoot;
using Idukki.UI;
using Idukki.Vehicles;
using Idukki.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Idukki.Tests.Play
{
    /// <summary>What makes the place alive: weather, people about their day, birds on the ground, clothes to buy, the driver's seat.</summary>
    public sealed partial class DrivingPlayTests
    {
        [UnityTest, Timeout(900000)]
        public IEnumerator RainWetsTheRoadIsHeardAndBringsOutUmbrellas()
        {
            Weather weather = Weather.Instance;
            Assert.IsNotNull(weather);
            yield return Seconds(0.5f);
            float haze = RenderSettings.fogDensity;
            float sun = RenderSettings.sun.intensity;
            Assert.AreEqual(1f, Weather.Hold, 0.001f);
            Vector3 road = _startPosition;
            Vector3 on = _startRotation * Vector3.forward;
            Vector3 eye = road - on * 9f + Vector3.up * 2.2f;
            Vector3 at = road + on * 25f + Vector3.up * 1.2f;
            yield return ShowMe("weather_clear", eye, at);
            weather.Set(Weather.Kind.Mist, true, true);
            yield return Seconds(0.4f);
            yield return ShowMe("weather_mist", eye, at);
            weather.Set(Weather.Kind.Rain, true, true);
            yield return Seconds(0.6f);
            yield return ShowMe("weather_rain", eye, at);
            weather.Set(Weather.Kind.Downpour, true, true);
            yield return Seconds(1.5f);
            Assert.AreEqual(1f, weather.Wet, 0.01f);
            Assert.Less(Weather.Hold, 0.85f, "a wet road holds less");
            Assert.Greater(RenderSettings.fogDensity, haze * 3f);
            Assert.Less(RenderSettings.sun.intensity, sun * 0.5f);
            Assert.IsTrue(weather.GetComponentsInChildren<AudioSource>().Any(s => s.isPlaying && s.volume > 0.1f), "rain is heard");
            yield return ShowMe("weather_downpour", eye, at);
            yield return OnFoot();
            road += on * 22f;
            if (Physics.Raycast(road + Vector3.up * 8f, Vector3.down, out RaycastHit tar, 20f, ~0, QueryTriggerInteraction.Ignore))
            {
                road = tar.point;
            }

            _player.GetComponent<PlayerWalker>().Teleport(road + Vector3.up * 0.3f, _startRotation.eulerAngles.y);
            yield return Seconds(1f);
            Person one = Somebody("Woman_Saree", road + on * 6f, -on, voice: 0);
            Person two = Somebody("Man_Mundu", road + on * 7f + Vector3.Cross(Vector3.up, on), -on, voice: 1);
            yield return Seconds(2f);
            foreach (Person p in new[] { one, two })
            {
                var umbrella = p.GetComponent<Umbrella>();
                Assert.IsNotNull(umbrella, p.name + " has an umbrella");
                Assert.Greater(umbrella.Open, 0.95f);
            }
            yield return ShowMe(
                "umbrellas",
                one.transform.position - on * 3.4f + Vector3.up * 1.6f,
                one.transform.position + Vector3.up * 1.2f
            );
            weather.Set(Weather.Kind.Clear, true, true);
            yield return Seconds(1.2f);
            Assert.Less(one.GetComponent<Umbrella>().Open, 0.05f, "down again");
            Assert.AreEqual(haze, RenderSettings.fogDensity, haze * 0.01f);
            Assert.AreEqual(sun, RenderSettings.sun.intensity, 0.01f);
            Object.Destroy(one.gameObject);
            Object.Destroy(two.gameObject);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator PeopleWalkTheRoadsTalkAndSitOnTheBenches()
        {
            yield return OnFoot();
            _player.GetComponent<PlayerWalker>().Teleport(_startPosition + Vector3.up * 0.3f, _startRotation.eulerAngles.y);
            yield return Settled();
            Passersby.Instance.On = true;
            for (int i = 0; i < 25 * FramesPerSecond && Passersby.Instance.Count < 5; i++)
            {
                yield return Frame();
            }

            Person[] walking = Passersby.Instance.People.ToArray();
            Assert.GreaterOrEqual(walking.Length, 5, "people on the road");
            Vector3[] from = walking.Select(p => p.transform.position).ToArray();
            yield return Seconds(8f);
            int moved = Enumerable
                .Range(0, walking.Length)
                .Count(i => walking[i] && (walking[i].transform.position - from[i]).magnitude > 4f);
            Assert.GreaterOrEqual(moved, walking.Length - 1, "they go somewhere");
            int women = walking.Count(p =>
                p.name != null
                && p.GetComponentsInChildren<SkinnedMeshRenderer>()
                    .Any(r => r.sharedMaterials.Any(m => m && (m.name.Contains("Woman") || m.name.Contains("Girl"))))
            );
            Debug.Log($"IDUKKI_PASSERSBY {walking.Length}, {women} of them women and girls");
            Person sits = Person
                .All.Where(p => p.Does is Person.Habit.Sit or Person.Habit.SitTalk)
                .OrderBy(p => (p.transform.position - _startPosition).sqrMagnitude)
                .FirstOrDefault();
            Assert.IsNotNull(sits, "somebody sits on a bench");
            sits.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            _player.GetComponent<PlayerWalker>().Teleport(sits.transform.position + sits.transform.forward * 7f + Vector3.up * 1.5f, 0f);
            yield return Settled();
            yield return Seconds(2f);
            Assert.IsTrue(sits.OnABench);
            Seat seat = Object
                .FindObjectsByType<Seat>()
                .OrderBy(s => (s.transform.position - sits.transform.position).sqrMagnitude)
                .First();
            float hips = sits.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Hips).position.y - seat.transform.position.y;
            Debug.Log($"IDUKKI_SEAT hips {hips:0.000} m over the seat");
            yield return ShowMe(
                "on_the_bench",
                sits.transform.position + sits.transform.TransformDirection(new Vector3(1.1f, 1.3f, 2.2f)),
                sits.transform.position + Vector3.up * 0.7f
            );
            yield return ShowMe(
                "on_the_bench_side",
                sits.transform.position + sits.transform.TransformDirection(new Vector3(2.4f, 0.8f, 0.2f)),
                sits.transform.position + Vector3.up * 0.6f
            );
            Assert.That(hips, Is.InRange(0.03f, 0.20f), "he sits on it");
            Person chats = Person.All.FirstOrDefault(p =>
                p.Does == Person.Habit.Chat && (p.transform.position - _player.transform.position).sqrMagnitude < 700f * 700f
            );
            if (chats)
            {
                _player
                    .GetComponent<PlayerWalker>()
                    .Teleport(chats.transform.position - chats.transform.right * 7f + Vector3.up * 0.5f, 0f);
                yield return Settled();
                yield return Seconds(2f);
                yield return ShowMe(
                    "auto_drivers_talk",
                    chats.transform.position + chats.transform.right * 3.5f + Vector3.up * 1.6f,
                    chats.transform.position + chats.transform.forward * 0.5f + Vector3.up * 1.1f
                );
            }
            Passersby.Instance.On = false;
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
            var follow = Camera.main.GetComponent<Idukki.Cameras.FollowCamera>();
            follow.SetView(Idukki.Cameras.FollowCamera.View.Driver);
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
            follow.SetView(Idukki.Cameras.FollowCamera.View.Chase);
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
            var view = Camera.main.GetComponent<Idukki.Cameras.OnFootCamera>();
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

        [UnityTest, Timeout(600000)]
        public IEnumerator TheDrummersOfAFestivalStrikeWithTheMusic()
        {
            Festival feast = Object.FindObjectsByType<Festival>(FindObjectsInactive.Include).OrderBy(x => x.Town).FirstOrDefault();
            if (!feast)
            {
                Assert.Ignore("no festival ground in the squares that are loaded");
            }

            feast.Hold(true);
            yield return Frame();
            var drummers = feast.GetComponentsInChildren<Drummer>();
            Assert.GreaterOrEqual(drummers.Length, 6, "a troupe");
            Vector3 heart = drummers.Aggregate(Vector3.zero, (a, d) => a + d.transform.position) / drummers.Length;
            Vector3 front = drummers[3].transform.forward;
            _vehicle.Teleport(heart + front * 26f + Vector3.up * 1.5f, Quaternion.LookRotation(front));
            yield return Seconds(1f);
            Drummer leader = drummers.First(d => d.HasDrum && d.name.EndsWith('4'));
            float low = 9f;
            float high = -9f;
            int strokes = 0;
            bool down = false;
            for (int i = 0; i < 6 * FramesPerSecond; i++)
            {
                yield return null;
                float gap = leader.Gap(true);
                low = Mathf.Min(low, gap);
                high = Mathf.Max(high, gap);
                if (!down && gap < 0.05f)
                {
                    strokes++;
                    down = true;
                }
                else if (gap > 0.07f)
                {
                    down = false;
                }
            }
            Debug.Log($"IDUKKI_FESTIVAL_TEST {feast.Town}: stick {low:0.000} to {high:0.000} m over the hide, {strokes} strokes in 6 s");
            Vector3 right = drummers[3].transform.right;
            yield return ShowMe("festival_troupe", heart + front * 6.5f + right * 2.5f + Vector3.up * 1.9f, heart + Vector3.up * 1.0f);
            yield return ShowMe(
                "festival_drummer",
                leader.transform.position + front * 1.9f + right * 0.9f + Vector3.up * 1.5f,
                leader.transform.position + Vector3.up * 1.05f
            );
            yield return ShowMe(
                "festival_listeners",
                heart - front * 1.2f + Vector3.up * 2.6f - right * 4.5f,
                heart + front * 9f + Vector3.up * 0.8f
            );
            yield return ShowMe(
                "festival_road",
                heart + front * 4f - right * 26f + Vector3.up * 2.2f,
                heart + front * 4f + Vector3.up * 2.6f
            );
            feast.Hold(false);
            Assert.Greater(low, -0.03f, "the stick goes into the drum");
            Assert.Less(low, 0.05f, "it reaches the hide");
            Assert.Greater(high, 0.08f, "it is lifted");
            Assert.Greater(strokes, 5, "it keeps striking");
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator TheSunGoesDownLampsComeOnAndMorningComes()
        {
            Daylight day = Daylight.Instance;
            Assert.IsNotNull(day);
            Light sun = RenderSettings.sun;
            var lamps = _vehicle.GetComponent<Headlamps>();
            Assert.IsNotNull(lamps);
            yield return Seconds(0.5f);
            float noon = sun.intensity;
            float sky = RenderSettings.ambientSkyColor.grayscale;
            Assert.IsFalse(lamps.On, "no lamps by day");
            Assert.AreEqual(0f, Daylight.Dark, 0.01f);
            Vector3 car = _vehicle.transform.position;
            Vector3 front = _vehicle.transform.forward;
            Vector3 right = _vehicle.transform.right;
            foreach (float hour in new[] { 6.5f, 7.0f, 17.3f, 18.3f, 18.8f, 23f })
            {
                day.Hold(hour);
                yield return Seconds(hour > 18f ? 5f : 1.5f);
                yield return ShowMe(
                    $"day_{hour * 10:000}_street",
                    car - front * 7f + Vector3.up * 2.4f,
                    car + front * 14f + Vector3.up * 1.2f
                );
                yield return ShowMe(
                    $"day_{hour * 10:000}_sun",
                    car + Vector3.up * 9f,
                    car
                        + Vector3.up * 9f
                        + (hour is > 18.6f or < 5f ? Daylight.MoonAt(hour) : Daylight.SunAt(hour)) * 10f
                        + Vector3.down * (hour > 8f && hour < 17f ? 4f : 0f)
                );
                yield return ShowMe(
                    $"day_{hour * 10:000}_front",
                    car + front * 9f + right * 2.5f + Vector3.up * 1.6f,
                    car + Vector3.up * 0.6f
                );
            }
            Texture usual = ReflectionProbe.defaultTexture;
            Texture asked = RenderSettings.customReflectionTexture;
            Debug.Log(
                $"IDUKKI_MIRROR {(usual ? usual.name + " " + usual.width : "none")}, "
                    + $"asked for {(asked ? asked.name + " " + asked.GetType().Name : "none")}, "
                    + $"probe {Object.FindAnyObjectByType<ReflectionProbe>().realtimeTexture}, "
                    + $"realtime probes {QualitySettings.realtimeReflectionProbes}"
            );
            {
                StreetLamp lamp = StreetLamp.All.OrderBy(l => (l.transform.position - car).sqrMagnitude).First();
                Vector3 post = lamp.transform.position;
                Vector3 over = lamp.transform.forward;
                Vector3 along = Vector3.Cross(Vector3.up, over);
                _vehicle.Teleport(post + over * 3f - along * 16f + Vector3.up * 0.8f, Quaternion.LookRotation(along));
                yield return Seconds(4f);
                day.Hold(19.6f);
                yield return Seconds(2f);
                Vector3 now = _vehicle.transform.position;
                yield return ShowMe("night_town", now - along * 8f + Vector3.up * 2.6f, now + along * 14f + Vector3.up * 1.2f);
                yield return ShowMe("night_town_back", now + along * 22f + Vector3.up * 1.8f, now + Vector3.up * 1.2f);
                yield return ShowMe("night_town_high", now - along * 45f + Vector3.up * 28f, now + along * 30f);
                foreach (
                    (string name, Vector3 way) in new[]
                    {
                        ("a", new Vector3(-900f, 0f, -300f)),
                        ("b", new Vector3(100f, 0f, -900f)),
                        ("c", new Vector3(500f, 0f, 700f)),
                    }
                )
                {
                    yield return ShowMe("night_hills_" + name, now + Vector3.up * 130f, now + Vector3.up * 60f + way);
                }

                _vehicle.Teleport(car + Vector3.up * 0.2f, Quaternion.LookRotation(front));
                yield return Settled();
                day.Hold(23f);
                yield return Seconds(1f);
            }
            Debug.Log(
                $"IDUKKI_NIGHT sun {noon:0.00} -> {sun.intensity:0.00}, sky {sky:0.00} -> "
                    + $"{RenderSettings.ambientSkyColor.grayscale:0.000}, {NightLights.Instance.Burning} lights burning of "
                    + $"{StreetLamp.All.Count} street lamps and {Shop.All.Count} shops"
            );
            Assert.Less(sun.intensity, noon * 0.35f, "only the moon");
            Assert.Less(RenderSettings.ambientSkyColor.grayscale, sky * 0.2f, "a dark sky");
            Assert.Greater(sun.transform.forward.y, -1.01f);
            Assert.Less(sun.transform.forward.y, 0f, "the moon shines down");
            Assert.IsTrue(lamps.On, "his lamps came on by themselves");
            Assert.IsTrue(lamps.Light && lamps.Light.enabled, "and light the road");
            Assert.Greater(NightLights.Instance.Burning, 0, "lamps by the road or in shops");
            yield return Tap(Key.L);
            yield return Seconds(0.3f);
            Assert.IsFalse(lamps.On, "switched off");
            yield return Tap(Key.L);
            yield return Seconds(0.3f);
            Assert.IsTrue(lamps.On, "and on");
            day.Release();
            float before = day.Hour;
            yield return Seconds(4f);
            Assert.Greater(day.Hour, before, "time goes on");
            day.ToMorning();
            Assert.AreEqual(Daylight.MorningHour, day.Hour, 0.01f);
            day.Hold(9.6f);
            yield return Seconds(1f);
            Assert.IsFalse(lamps.On);
            Assert.AreEqual(noon, sun.intensity, 0.02f, "the same forenoon as before");
            Assert.AreEqual(sky, RenderSettings.ambientSkyColor.grayscale, 0.01f);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator EarthGathersOnTheJeepAndRainWashesItOff()
        {
            yield return ToTheTrack();
            var dirt = _vehicle.GetComponent<VehicleDirt>();
            float before = dirt.Amount;
            dirt.Amount = 0.1f;
            TrailSurface track = Object.FindObjectsByType<TrailSurface>().OrderBy(t => t.name.Length).ThenBy(t => t.name).First();
            int from = Mathf.Min(40, track.Count - 2);
            Vector3 way = track.Point(from + 1) - track.Point(from);
            way.y = 0f;
            _vehicle.Teleport(track.Point(from) + Vector3.up * 0.8f, Quaternion.LookRotation(way));
            yield return Settled();
            Hold(Key.W);
            float off = 0f;
            for (int i = 0; i < 9 * FramesPerSecond; i++)
            {
                yield return Frame();
                off = Mathf.Max(off, _vehicle.OffTheTarmac);
            }
            Hold();
            Assert.Greater(off, 0.5f, "on bare ground");
            Assert.Greater(dirt.Amount, 0.115f, "it gets dirty");
            _vehicle.Teleport(_startPosition + Vector3.up * 0.2f, _startRotation);
            yield return Settled();
            foreach (float much in new[] { 0f, 0.4f, 0.9f })
            {
                dirt.Amount = much;
                yield return ShowMe(
                    $"dirt_{much * 10:0}",
                    _vehicle.transform.TransformPoint(new Vector3(-3.4f, 1.1f, 3.6f)),
                    _vehicle.transform.TransformPoint(new Vector3(0f, 0.3f, 0f))
                );
            }
            Weather.Instance.Set(Weather.Kind.Downpour, true, true);
            yield return Seconds(6f);
            Assert.Less(dirt.Amount, 0.885f, "the rain washes it");
            Weather.Instance.Set(Weather.Kind.Clear, true, true);
            dirt.Amount = before;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator SomebodySweepsAYardWithTheBroomOnTheGround()
        {
            yield return OnFoot();
            Person one = Person
                .All.Where(p => p.Does == Person.Habit.Sweep)
                .OrderBy(p => (p.transform.position - _startPosition).sqrMagnitude)
                .FirstOrDefault();
            Assert.IsNotNull(one, "somebody sweeps");
            Vector3 at = one.transform.position;
            _player.GetComponent<PlayerWalker>().Teleport(at + one.transform.forward * 9f + Vector3.up * 2f, 0f);
            yield return Settled();
            one = Person.All.Where(p => p.Does == Person.Habit.Sweep).OrderBy(p => (p.transform.position - at).sqrMagnitude).First();
            one.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            yield return Seconds(2f);
            var broom = one.GetComponentInChildren<Broom>();
            Assert.IsNotNull(broom);
            float worst = 0f;
            Vector3 was = broom.transform.position;
            float moved = 0f;
            for (int i = 0; i < 4 * FramesPerSecond; i++)
            {
                yield return Frame();
                worst = Mathf.Max(worst, Mathf.Abs(broom.transform.TransformPoint(Vector3.down * 0.82f).y - one.transform.position.y));
                moved += (broom.transform.position - was).magnitude;
                was = broom.transform.position;
            }
            Debug.Log($"IDUKKI_BROOM at most {worst:0.00} m off the ground, moved {moved:0.0} m");
            Assert.Greater(moved, 1f, "it is moved");
            yield return ShowMe(
                "sweeping",
                one.transform.TransformPoint(new Vector3(1.9f, 1.3f, 2.6f)),
                one.transform.TransformPoint(new Vector3(0f, 0.75f, 0.2f))
            );
            Assert.Less(worst, 0.35f, "its ribs are on the ground");
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator ALoadIsTakenFromATraderAndPaidForWhole()
        {
            var work = _player.GetComponent<GoodsWork>();
            var fares = _player.GetComponent<FareWork>();
            Assert.AreEqual(116, GoodsWork.PayFor(1000f, false));
            Assert.AreEqual(70, GoodsWork.PayFor(1000f, true));
            string[] trades =
            {
                "Cardamom traders",
                "Pepper and coffee",
                "Rice and flour mill",
                "Seeds and manure",
                "Vegetables and fruits",
            };
            Shop Trader() =>
                Shop
                    .All.Where(s => trades.Contains(s.Trade))
                    .OrderBy(s => (s.transform.position - _vehicle.transform.position).sqrMagnitude)
                    .FirstOrDefault();
            var go = SetHimDown.Make();
            foreach (
                var village in Object
                    .FindAnyObjectByType<MapNames>()
                    .Entries.Where(e => e.What is MapNames.Kind.Place or MapNames.Kind.Important)
                    .Select(e => new Vector3(e.At.x, _startPosition.y, e.At.y))
                    .Where(WorldStreamer.Instance.Exists)
                    .OrderBy(p => (p - _startPosition).sqrMagnitude)
                    .Take(24)
            )
            {
                if (Trader())
                {
                    break;
                }

                go.Go(village);
                yield return null;
                for (int i = 0; i < 4000 && go.Going; i++)
                {
                    yield return null;
                }

                yield return Settled();
            }
            Shop shop = Trader();
            Assert.IsNotNull(shop, "a trader in one of the nearest villages");
            RoadGraph road = RoadGraph.Instance;
            void Put(Vector3 near)
            {
                int at = Route.Nearest(road, near);
                var on = new System.Collections.Generic.List<int>();
                road.Next(at, on);
                Vector3 way = on.Count > 0 ? road.Point(on[0]) - road.Point(at) : Vector3.forward;
                way.y = 0f;
                _vehicle.Teleport(road.Point(at) + Vector3.up * 0.7f, Quaternion.LookRotation(way));
            }
            Put(shop.transform.position);
            yield return Settled();
            Hold(Key.Space);
            yield return Seconds(3f);
            Assert.IsNotEmpty(
                work.Offer,
                $"he stands {Vector3.Distance(shop.transform.position, _vehicle.transform.position):0} m from {shop.Trade}"
            );
            Assert.AreEqual(work.Offer, fares.Offer);
            int money = Idukki.Core.SaveGame.Current.Money;
            Hold();
            yield return Tap(Key.T);
            Assert.AreEqual(GoodsWork.Stage.Loading, work.Now);
            Assert.AreEqual(FareWork.Stage.Off, fares.Now);
            yield return Seconds(6f);
            Assert.AreEqual(GoodsWork.Stage.Carrying, work.Now);
            Assert.IsNotEmpty(work.DestinationName);
            Assert.IsNotNull(WorldMap.Goal);
            yield return ShowMe(
                "load",
                _vehicle.transform.TransformPoint(new Vector3(-2.6f, 1.7f, -4.2f)),
                _vehicle.transform.TransformPoint(new Vector3(0f, 0.4f, -0.8f))
            );
            int pay = work.Pay;
            Put(work.Destination);
            yield return Settled();
            for (int i = 0; i < 300 && work.Now != GoodsWork.Stage.None; i++)
            {
                yield return Frame();
            }

            Assert.AreEqual(GoodsWork.Stage.None, work.Now, "handed over");
            Assert.That(Idukki.Core.SaveGame.Current.Money - money, Is.InRange(Mathf.RoundToInt(pay * 0.3f), pay));
            Idukki.Core.SaveGame.Current.Money = money;
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator ABusDrivesTheRoadStopsAtTheShelterAndCanBeDriven()
        {
            GameObject kind = Resources
                .FindObjectsOfTypeAll<TrafficDriver>()
                .First(t => t.name.Contains("Bus_Red") && !t.gameObject.scene.IsValid())
                .gameObject;
            RoadGraph road = RoadGraph.Instance;
            yield return OnFoot();
            // The nearest village with a shelter: not every one has one.
            BusStop stop = null;
            var go = SetHimDown.Make();
            foreach (
                var village in Object
                    .FindAnyObjectByType<MapNames>()
                    .Entries.Where(e => e.What is MapNames.Kind.Place or MapNames.Kind.Important)
                    .Select(e => new Vector3(e.At.x, _startPosition.y, e.At.y))
                    .Where(WorldStreamer.Instance.Exists)
                    .OrderBy(p => (p - _startPosition).sqrMagnitude)
                    .Take(24)
            )
            {
                stop = BusStop.All.OrderBy(b => (b.transform.position - _player.transform.position).sqrMagnitude).FirstOrDefault();
                if (stop)
                {
                    break;
                }

                go.Go(village);
                yield return null;
                for (int i = 0; i < 4000 && go.Going; i++)
                {
                    yield return null;
                }

                yield return Settled();
            }
            Assert.IsNotNull(stop, "a shelter in one of the nearest villages");
            _player.GetComponent<PlayerWalker>().Teleport(stop.transform.position + stop.transform.forward * 9f + Vector3.up * 1.5f, 0f);
            yield return Settled();
            // It comes along the road that passes the shelter, from seventy metres before it.
            var near = new System.Collections.Generic.List<int>();
            var next = new System.Collections.Generic.List<int>();
            road.Around(stop.transform.position, 14f, near);
            near = near.Where(i => road.HalfWidth(i) >= 2.2f).ToList();
            Assert.IsNotEmpty(near, "a road beside the shelter");
            int at = near.OrderBy(i => (road.Point(i) - stop.transform.position).sqrMagnitude).First();
            int towards = at;
            int dir = 1;
            int k = at;
            while (k > 0 && road.SameRoad(k, k - 1) && (road.Point(k) - road.Point(at)).magnitude < 60f)
            {
                k--;
            }

            if ((road.Point(k) - road.Point(at)).magnitude < 25f)
            {
                k = at;
                dir = -1;
                while (k + 1 < road.Count && road.SameRoad(k, k + 1) && (road.Point(k) - road.Point(at)).magnitude < 60f)
                {
                    k++;
                }
            }
            towards = k + dir;
            var bus = Object.Instantiate(kind, new Vector3(0f, -500f, 0f), Quaternion.identity).GetComponent<TrafficDriver>();
            yield return null;
            bus.SetOff(k, towards, 5);
            var vehicle = bus.GetComponent<VehicleController>();
            float fastest = 0f;
            float tilt = 1f;
            bool stood = false;
            Vector3 from = road.Point(k);
            yield return Seconds(1.5f);
            for (int i = 0; i < 70 * FramesPerSecond && !stood; i++)
            {
                yield return Frame();
                fastest = Mathf.Max(fastest, vehicle.SpeedKmh);
                tilt = Mathf.Min(tilt, vehicle.transform.up.y);
                stood |= bus.AtStop;
                if (i == 60)
                {
                    Transform b = vehicle.transform;
                    yield return ShowMe(
                        "bus_on_the_road",
                        b.TransformPoint(new Vector3(-6.5f, 1.4f, 8.5f)),
                        b.TransformPoint(new Vector3(0f, 0.6f, 0.4f))
                    );
                    yield return ShowMe(
                        "bus_inside",
                        b.TransformPoint(new Vector3(0.05f, 1.35f, 2.4f)),
                        b.TransformPoint(new Vector3(0f, 0.7f, -3f))
                    );
                }
            }
            Debug.Log(
                $"IDUKKI_BUS fastest {fastest:0} km/h, least upright {tilt:0.00}, stopped {stood}, went {(vehicle.transform.position - from).magnitude:0} m"
            );
            Assert.Greater(fastest, 8f, "it drives");
            Assert.Greater(tilt, 0.8f, "and stays on its wheels");
            Assert.IsTrue(stood, "it stops at the shelter");
            yield return ShowMe(
                "bus_at_the_stop",
                vehicle.transform.TransformPoint(new Vector3(-7f, 2f, 7f)),
                vehicle.transform.TransformPoint(new Vector3(0f, 0.6f, 0f))
            );
            // The player takes it.
            Assert.IsTrue(_player.GetInto(vehicle));
            yield return Seconds(1f);
            float was = vehicle.SpeedKmh;
            Hold(Key.W);
            yield return Seconds(5f);
            Hold();
            Assert.Greater(vehicle.SpeedKmh, was + 4f, "he drives it");
            yield return ShowMe(
                "bus_driver",
                vehicle.transform.TransformPoint(new Vector3(2.6f, 1.5f, 4.4f)),
                vehicle.transform.TransformPoint(new Vector3(0.7f, 1.05f, 2.8f))
            );
            _player.GetInto(_jeep);
            yield return Seconds(0.3f);
            Object.Destroy(bus.gameObject);
        }
    }
}
