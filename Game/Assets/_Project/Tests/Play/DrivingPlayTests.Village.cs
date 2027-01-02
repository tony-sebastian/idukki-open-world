using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Idukki.Player;
using Idukki.UI;
using NUnit.Framework;
using OpenWorld.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Idukki.Tests.Play
{
    public sealed partial class DrivingPlayTests
    {
        [UnityTest]
        public IEnumerator HeSleepsAndSavesAtHomeAndBuysTheHouseByTheClub()
        {
            yield return OnFoot();
            var walker = _player.GetComponent<PlayerWalker>();
            var life = _player.GetComponent<HomeLife>();
            var home = Idukki.World.House.All.First(h => h.Price == 0);
            _health.Damage(30f);
            walker.Teleport(home.Bed.position, 90f);
            yield return Seconds(0.4f);
            Assert.AreEqual("Sleep and save", life.Offer);
            yield return Tap(Key.E);
            yield return Seconds(4f);
            Assert.AreEqual(PlayerHealth.Max, _health.Current, 0.01f, "rested");
            Assert.IsTrue(System.IO.File.Exists(Idukki.Core.SaveGame.FilePath), "the game is saved");
            Assert.AreEqual(0f, life.Dark, 0.01f, "awake again");
            var sale = Idukki.World.House.All.Where(h => h.Price > 0).OrderBy(h => h.Price).First();
            Assert.IsFalse(sale.Owned);
            walker.Teleport(sale.Outside.position, 0f);
            yield return Settled();
            sale = Idukki.World.House.All.Where(h => h.Price > 0).OrderBy(h => h.Price).First();
            walker.Teleport(sale.Outside.position, 0f);
            yield return Seconds(0.6f);
            Assert.Less(sale.DoorOpen, 0.01f, "another man's door stays shut");
            StringAssert.Contains("Buy", life.Offer);
            int had = Idukki.Core.SaveGame.Current.Money;
            yield return Tap(Key.E);
            Assert.IsTrue(sale.Owned, "bought");
            Assert.AreEqual(had - sale.Price, Idukki.Core.SaveGame.Current.Money);
            walker.Teleport(sale.transform.TransformPoint(new Vector3(-1.7f, 0.5f, 4.3f)), sale.transform.eulerAngles.y + 180f);
            yield return Seconds(0.4f);
            Assert.AreEqual("Open the door", life.Offer);
            yield return Tap(Key.E);
            yield return Seconds(1.2f);
            Assert.Greater(sale.DoorOpen, 0.9f, "and now he can open it");
            Assert.AreEqual("Close the door", life.Offer);
            yield return Tap(Key.E);
            yield return Seconds(1.2f);
            Assert.Less(sale.DoorOpen, 0.01f, "and shut it");
            string path = Idukki.Core.SaveGame.FilePath;
            Idukki.Core.SaveGame.FilePath = path;
            Assert.IsTrue(sale.Owned, "still his after loading the game again");
            Assert.AreEqual(home.Name, Idukki.Core.SaveGame.Current.Home);
            System.IO.File.Delete(path);
            Idukki.Core.SaveGame.FilePath = path;
            walker.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
            yield return Seconds(0.3f);
        }

        [UnityTest]
        public IEnumerator PeopleWalkTurnToThePlayerAndAnswerWhenSpokenTo()
        {
            yield return OnFoot();
            yield return SomebodyWalksHisBeat();
            // The walker may have been in another square of the world, and going to him can send the start's square away with everybody in it: so the driver by
            // the start is looked for only once the player is back there. (Taking "the first walker" and the driver together broke as soon as another test
            // changed the order the squares were loaded in.)
            _player.GetComponent<PlayerWalker>().Teleport(_startPosition + Vector3.up * 0.3f, 0f);
            yield return Settled();
            OpenWorld.People.Person driver = OpenWorld.People.Person.All.LastOrDefault(p =>
                p.Is == OpenWorld.People.Person.Role.AutoDriver && p.name.Contains("start")
            );
            Assert.IsNotNull(driver, "the driver of the auto near the start");
            yield return HeTurnsToHim(driver);
            yield return HeAnswers(driver);
        }

        // The walker is far away and not drawn; go and stand where he can be seen, then watch him cover ground.
        IEnumerator SomebodyWalksHisBeat()
        {
            OpenWorld.People.Person walker = OpenWorld
                .People.Person.All.Where(p => p.Walks)
                .OrderBy(p => (p.transform.position - _startPosition).sqrMagnitude)
                .FirstOrDefault();
            Assert.IsNotNull(walker, "somebody walking");
            yield return NineMetresBeside(walker, 1f);
            Vector3 was = walker.transform.position;
            yield return Seconds(7f);
            float covered = Vector3.Distance(was, walker.transform.position);
            Assert.That(covered, Is.InRange(3f, 12f), "he walks his beat at a walking pace");
            yield return NineMetresBeside(walker, 0.3f); // his way may have bent towards the player
            Assert.IsFalse(walker.Attending, "and takes no notice of somebody nine metres off");
        }

        IEnumerator HeTurnsToHim(OpenWorld.People.Person driver)
        {
            Vector3 front = driver.transform.position - driver.transform.right * 1.6f; // ahead of the auto, not inside it
            float facing = Quaternion.LookRotation(driver.transform.position - front).eulerAngles.y;
            _player.GetComponent<PlayerWalker>().Teleport(front + Vector3.up * 0.1f, facing);
            yield return Seconds(2f);
            Assert.IsTrue(driver.Attending, "he notices the player");
            Vector3 toPlayer = _player.transform.position - driver.transform.position;
            toPlayer.y = 0f;
            Assert.Greater(Vector3.Dot(driver.transform.forward, toPlayer.normalized), 0.8f, "and turns to face him");
        }

        IEnumerator HeAnswers(OpenWorld.People.Person driver)
        {
            var talk = _player.GetComponent<Idukki.Player.Talk>();
            Assert.AreSame(driver, talk.Near, "the player can speak to him");
            var hud = Object.FindAnyObjectByType<Hud>();
            StringAssert.Contains("Talk", hud.Root.Q<Label>("prompt").text);
            yield return Tap(Key.E);
            Assert.IsTrue(talk.Speaking, "he answers");
            Assert.IsNotEmpty(talk.Said);
            Assert.IsNotEmpty(talk.Means);
            string first = talk.Said;
            yield return Frame();
            Assert.AreEqual(Idukki.Core.Malayalam.Of(first), hud.Root.Q<Label>("said").text, "his words are on the screen");
            talk.Speak(driver);
            Assert.AreNotEqual(first, talk.Said, "he does not say the same thing twice running");
            yield return Seconds(5f);
            Assert.IsFalse(talk.Speaking, "the subtitle goes after a few seconds");
        }

        [UnityTest]
        public IEnumerator BirdsAreSeenInTheSkyAndHeardInTheTrees()
        {
            var sky = Idukki.Nature.BirdLife.Instance;
            var song = Object.FindAnyObjectByType<Idukki.Audio.NatureSound>();
            Assert.IsNotNull(sky, "bird life");
            Assert.IsNotNull(song, "bird song");
            yield return Seconds(20f);
            Assert.GreaterOrEqual(sky.InTheAir, 3, "kites circling and at least one party crossing");
            Assert.GreaterOrEqual(song.CallsStarted, 1, "birds have called");
            Assert.IsNotEmpty(song.LastBird);
            foreach ((string kind, Transform body, Transform left, Transform right) in sky.Birds())
            {
                ItFliesAsItsKindDoes(sky, kind, body, left, right);
            }

            Assert.IsTrue(sky.Birds().Any(b => Soars(b.kind)), "a kite or an eagle is up");
            yield return TheSmallBirdsBeatTheirWingsAndFly(sky);
        }

        static bool Soars(string kind) => kind.Contains("kite") || kind.Contains("eagle");

        void ItFliesAsItsKindDoes(Idukki.Nature.BirdLife sky, string kind, Transform body, Transform left, Transform right)
        {
            // Clear of the ground by 5 m, or by the least its own kind flies at: the kingfisher follows the water at 2.5 to 6 m (BirdFactory), and
            // one cruising at 4.14 m twice failed a build that was sound. A party that has just taken wing is asked for as much as it has climbed.
            float least = Mathf.Min(5f, sky.Kinds.First(k => k.Name == kind).HeightMin) * sky.Climbed(body) - 0.05f;
            Assert.Greater(body.position.y - Idukki.Nature.BirdLife.Ground(body.position), least, kind + " is clear of the ground");
            Assert.Less(Vector3.Distance(body.position, _vehicle.transform.position), 450f, kind + " is within sight");
            Assert.AreEqual(
                Quaternion.Angle(Quaternion.identity, left.localRotation),
                Quaternion.Angle(Quaternion.identity, right.localRotation),
                0.5f,
                kind + ": both wings do the same"
            );
        }

        // Some kinds glide between bursts of wing-beats, so any of the small birds will do, and there is time for a glide to end.
        static IEnumerator TheSmallBirdsBeatTheirWingsAndFly(Idukki.Nature.BirdLife sky)
        {
            (Transform Wing, Quaternion Folded, Vector3 From)[] small = sky.Birds()
                .Where(b => !Soars(b.kind))
                .Select(b => (b.rightWing, b.rightWing.localRotation, b.body.position))
                .ToArray();
            Assert.IsNotEmpty(small, "a party of smaller birds is crossing");
            float beat = 0f;
            float flown = 0f;
            for (int i = 0; i < 440 && (beat <= 8f || flown <= 1f); i++)
            {
                yield return Frame();
                foreach ((Transform wing, Quaternion folded, Vector3 from) in small.Where(b => b.Wing))
                {
                    beat = Mathf.Max(beat, Quaternion.Angle(folded, wing.localRotation));
                    flown = Mathf.Max(flown, Vector3.Distance(from, wing.parent.position));
                }
            }

            Assert.Greater(beat, 8f, "their wings beat");
            Assert.Greater(flown, 1f, "and they fly");
        }

        /// <summary>Every open shop round the start has somebody in it behind the counter, one can walk up to the counter from the road, and what is sold is
        /// paid for and does him good.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator HeBuysTeaAtAShopAndThereIsSomebodyInEveryOne()
        {
            yield return OnFoot();
            _player.GetComponent<PlayerWalker>().Teleport(_startPosition + Vector3.up * 0.3f, 0f);
            yield return Settled();
            var shops = Idukki.World.Shop.All.OrderBy(s => Vector3.Distance(s.transform.position, _startPosition)).ToArray();
            Assert.GreaterOrEqual(shops.Length, 4, "open shops near the start");
            string[] trades = shops.Take(12).Select(s => s.Trade).ToArray();
            Assert.GreaterOrEqual(trades.Distinct().Count(), Mathf.Min(6, shops.Length - 1), "they differ: " + string.Join(", ", trades));
            string[] empty = shops
                .Where(s => !OpenWorld.People.Person.All.Any(p => (p.transform.position - s.Keeper.position).sqrMagnitude < 0.6f))
                .Select(s => $"nobody in {s.Trade} at {s.transform.position:0}")
                .ToArray();
            var blocked = new List<string>();
            yield return HeWalksUpToTheCounters(shops.Where(x => x.Sells.Length > 0).Take(4).ToArray(), blocked);
            yield return HeDrinksTea(shops.First(s => s.Trade == "Tea shop"));
            Assert.IsEmpty(string.Join("; ", empty));
            Assert.IsEmpty(string.Join("; ", blocked));
        }

        IEnumerator HeWalksUpToTheCounters(Idukki.World.Shop[] shops, List<string> blocked)
        {
            var walker = _player.GetComponent<PlayerWalker>();
            foreach (var s in shops)
            {
                Vector3 road = s.Stand.position - s.Stand.forward * 3.2f;
                walker.Teleport(road + Vector3.up * 1f, s.Stand.eulerAngles.y);
                yield return Seconds(0.8f);
                walker.WalkTo(s.Stand.position);
                yield return Seconds(3.5f);
                Vector3 off = _player.transform.position - s.Stand.position;
                if (new Vector2(off.x, off.z).magnitude >= 0.8f || Mathf.Abs(off.y) >= 0.4f)
                {
                    blocked.Add($"{s.Trade} at {s.transform.position:0}: he is {off} from the counter");
                }
            }
        }

        IEnumerator HeDrinksTea(Idukki.World.Shop tea)
        {
            _health.Restore();
            _health.Damage(50f);
            _player.GetComponent<PlayerWalker>().Teleport(tea.Stand.position + Vector3.up * 0.1f, tea.Stand.eulerAngles.y);
            yield return Seconds(1.2f);
            yield return ShowMe(
                "tea_shop",
                tea.transform.TransformPoint(new Vector3(-0.9f, 1.75f, 3.6f)),
                tea.transform.TransformPoint(new Vector3(0.2f, 1.05f, -0.8f))
            );
            StringAssert.Contains("Tea", _player.GetComponent<HomeLife>().Offer);
            int had = Idukki.Core.SaveGame.Current.Money;
            float felt = _health.Current;
            yield return Tap(Key.E);
            Assert.AreEqual(had - tea.Price, Idukki.Core.SaveGame.Current.Money, "paid");
            Assert.Greater(_health.Current, felt + 15f, "and it did him good");
            Assert.AreEqual(tea.Thanks.said, _player.GetComponent<Idukki.Player.Talk>().Said);
        }

        [UnityTest]
        public IEnumerator RunningWaterIsHeardWhereItRunsAndNowhereElse()
        {
            var water = Object.FindAnyObjectByType<OpenWorld.Audio.WaterSound>();
            Assert.IsNotNull(water);
            Assert.IsFalse(OpenWorld.Audio.WaterSound.Sounds(60f, 0f, out _, out _), "a still lake is silent");
            Assert.IsTrue(OpenWorld.Audio.WaterSound.Sounds(0.8f, 0.05f, out var kind, out _));
            Assert.AreEqual(OpenWorld.Audio.WaterSound.Kind.Brook, kind);
            yield return OnFoot();
            var walker = _player.GetComponent<PlayerWalker>();
            Vector4 river = OpenWorld
                .World.WaterMap.All.SelectMany(m => m.Points)
                .Where(p => p.w is > 2.5f and < 15f)
                .OrderBy(p => (new Vector3(p.x, p.y, p.z) - _startPosition).sqrMagnitude)
                .First();
            GameObject deck = Platform(new Vector3(river.x, river.y + 6f, river.z), new Vector3(6f, 1f, 6f));
            walker.Teleport(new Vector3(river.x, river.y + 6.1f, river.z), 0f);
            yield return Seconds(2.5f);
            float by = water.Level(OpenWorld.Audio.WaterSound.Kind.River) + water.Level(OpenWorld.Audio.WaterSound.Kind.Falls);
            Assert.Greater(by, 0.2f, "loud over the river");
            walker.Teleport(new Vector3(river.x, river.y + 6.1f, river.z) + Vector3.up * 0.01f, 0f);
            deck.transform.position += Vector3.up * 200f;
            walker.Teleport(new Vector3(river.x, river.y + 206.1f, river.z), 0f);
            yield return Seconds(2.5f);
            Assert.Less(
                water.Level(OpenWorld.Audio.WaterSound.Kind.River)
                    + water.Level(OpenWorld.Audio.WaterSound.Kind.Falls)
                    + water.Level(OpenWorld.Audio.WaterSound.Kind.Brook),
                0.01f,
                "not two hundred metres above it"
            );
            Object.Destroy(deck);
            walker.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
        }

        IEnumerator NineMetresBeside(OpenWorld.People.Person walker, float seconds)
        {
            Vector3 beside = walker.transform.position + walker.transform.right * 9f;
            _player.GetComponent<PlayerWalker>().Teleport(beside + Vector3.up * 0.3f, 0f);
            yield return Seconds(seconds);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator HisDoorOpensThoughHeStandsBehindItAndHeStaysWhereHeIs()
        {
            // The owner, 2027-01-02, 13:27: it pushed him aside.
            yield return OnFoot();
            var walker = _player.GetComponent<PlayerWalker>();
            var home = Idukki.World.House.All.First(h => h.Price == 0);
            walker.Teleport(home.Bed.position, 90f);
            yield return Seconds(0.5f);
            if (!home.DoorIsOpen)
            {
                home.TurnDoor();
                yield return Seconds(1.2f);
            }

            Collider leaf = home.GetComponentsInChildren<Collider>().OrderBy(c => Vector3.Distance(c.bounds.center, home.Leaf)).First();
            Physics.SyncTransforms();
            Vector3 behind = leaf.bounds.center;
            behind.y = home.Inside.position.y + 0.05f;
            home.TurnDoor();
            yield return Seconds(1.2f);
            walker.Teleport(behind, 0f);
            yield return Seconds(0.5f);
            Vector3 stood = walker.transform.position;
            foreach (float open in new[] { 1f, 0f, 1f })
            {
                home.TurnDoor();
                yield return Seconds(1.2f);
                Assert.AreEqual(open, home.DoorOpen, 0.05f, "it turns all the way");
                Assert.Less(Vector3.Distance(walker.transform.position, stood), 0.05f, "and he has not been moved");
            }

            walker.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
            yield return Seconds(0.5f);
        }
    }
}
