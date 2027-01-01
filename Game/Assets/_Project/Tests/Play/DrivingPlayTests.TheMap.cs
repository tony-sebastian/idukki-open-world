using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Idukki.Core;
using Idukki.Player;
using Idukki.Rules.OnFoot;
using Idukki.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Idukki.Tests.Play
{
    public sealed partial class DrivingPlayTests
    {
        [UnityTest]
        public IEnumerator TheLargeMapOpensNamesPlacesAndShowsTheWayByRoad()
        {
            WorldMap map = Object.FindAnyObjectByType<WorldMap>();
            Assert.IsNotNull(map, "the map");
            yield return Tap(Key.M);
            yield return Seconds(0.2f);
            Assert.IsTrue(map.Open, "M opens it");
            Assert.AreEqual(0f, Time.timeScale, "the world waits");
            var written = new List<string>();
            map.Root.Query<UnityEngine.UIElements.Label>(className: "mark__name").ForEach(l => written.Add(l.text));
            CollectionAssert.Contains(written, "Kunnimanikkavu");
            CollectionAssert.Contains(written, "Your house");
            Assert.Greater(written.Count, 6, string.Join(", ", written));
            var sale = Idukki.World.House.All.Where(h => h.Price > 0).OrderBy(h => h.Price).First();
            map.Mark(sale.transform.position);
            Assert.Greater(WorldMap.Way.Count, 10, "a way by road");
            float straight = Vector3.Distance(_player.transform.position, sale.transform.position);
            float way = Idukki.World.Route.Length(WorldMap.Way);
            Assert.That(way, Is.InRange(straight * 0.8f, straight * 8f + 200f), "of a sensible length");
            for (int i = 1; i < WorldMap.Way.Count; i++)
            {
                Assert.Less(Vector3.Distance(WorldMap.Way[i - 1], WorldMap.Way[i]), 14f, "without jumps");
            }

            yield return Tap(Key.Escape);
            yield return Seconds(0.2f);
            Assert.IsFalse(map.Open, "Esc closes it");
            Assert.AreEqual(PauseMenu.Page.Closed, _menu.Current, "and nothing else opens");
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsNotNull(WorldMap.Goal);
            _vehicle.Teleport(sale.Parking.position, sale.Parking.rotation);
            yield return Seconds(2.5f);
            Assert.IsNull(WorldMap.Goal, "the mark goes once he is there");
        }

        [UnityTest]
        public IEnumerator EscapePausesTheWorldAndResumesIt()
        {
            yield return Tap(Key.Escape);
            Assert.AreEqual(PauseMenu.Page.Pause, _menu.Current);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(GameState.MenuOpen);
            Vector3 held = _vehicle.transform.position;
            Hold(Key.W);
            yield return Seconds(1f);
            Hold();
            Assert.Less(Vector3.Distance(held, _vehicle.transform.position), 0.05f, "nothing moves while paused");
            yield return Tap(Key.Escape);
            Assert.AreEqual(PauseMenu.Page.Closed, _menu.Current);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(GameState.MenuOpen);
        }

        // The owner, 2027-01-01: started in the settings, he plays as he likes, and stops it there again; one text file says it all.
        [UnityTest]
        public IEnumerator ARecordingIsStartedAndStoppedInTheSettingsAndSaysWhatHeDid()
        {
            _menu.Show(PauseMenu.Page.Graphics);
            yield return Press("record");
            Assert.AreEqual(PauseMenu.Page.Closed, _menu.Current, "he can play at once");
            Assert.IsNotNull(Idukki.DevTools.RideRecorder.Instance, "the recording goes on");
            for (float t = 0f; t < 60f && Idukki.DevTools.RideRecorder.Instance.Seconds < 8.5f; t += 0.5f)
            {
                yield return Seconds(0.5f); // by the recorder's own clock, which is the player's: one part is left out and put back
            }

            yield return Tap(Key.Escape);
            _menu.Show(PauseMenu.Page.Graphics);
            yield return null;
            Assert.AreEqual("Stop and save", _menu.Root.Q<Button>("record").text);
            yield return Press("record");
            Assert.IsNull(Idukki.DevTools.RideRecorder.Instance, "it has stopped");
            string told = _menu.Root.Q<Label>("record-status").text;
            StringAssert.StartsWith("Saved: ", told);
            string report = System.IO.File.ReadAllText(told.Substring("Saved: ".Length));
            StringAssert.Contains("Build: commit", report);
            StringAssert.Contains("The worst moments", report);
            StringAssert.Contains("shadows:", report, "one part was tried");
            StringAssert.Contains("pressed ", report, "his buttons are in it");
        }

        [UnityTest]
        public IEnumerator InTheSettingsHeSetsTheHourAndSeesIt()
        {
            _menu.Show(PauseMenu.Page.Graphics);
            yield return Press("hour-0");
            Assert.AreEqual(0f, Idukki.World.Daylight.Instance.Hour, 0.01f);
            yield return Press("hour-12");
            Assert.AreEqual(12f, Idukki.World.Daylight.Instance.Hour, 0.01f);
            Assert.AreEqual("It is 12:00 pm", _menu.Root.Q<Label>("hour-now").text);
            Assert.IsTrue(_menu.Root.Q<Button>("hour-12").ClassListContains("choice--on"));
            _menu.Show(PauseMenu.Page.Closed);
            yield return Seconds(0.5f);
            Assert.AreEqual(0f, Idukki.World.Daylight.Dark, 0.01f, "broad daylight");
        }

        IEnumerator Press(string name)
        {
            Button button = _menu.Root.Q<Button>(name);
            using (NavigationSubmitEvent press = NavigationSubmitEvent.GetPooled())
            {
                press.target = button;
                button.SendEvent(press);
            }

            yield return null;
        }

        // The owner's rule of 2026-12-30: a log sent in must say what the game ran on, what was on the screen and what happened.
        [UnityTest]
        public IEnumerator TheLogSaysWhatTheGameRunsOnWhatIsOnTheScreenAndWhatHappened()
        {
            string path = Idukki.Diagnostics.GameLog.FilePath;
            Assert.IsNotNull(path, "a log file for this run");
            Assert.IsNotNull(Idukki.Diagnostics.Diary.Instance, "and its keeper");
            yield return Tap(Key.Escape);
            yield return Seconds(0.3f);
            Idukki.Diagnostics.Diary.Instance.Everything();
            yield return Tap(Key.Escape);
            yield return Seconds(0.3f);
            string log;
            using (
                var file = new System.IO.FileStream(path, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.ReadWrite)
            )
            using (var reader = new System.IO.StreamReader(file))
            {
                log = reader.ReadToEnd();
            }

            foreach (
                string said in new[]
                {
                    " start: game ",
                    " start: pc ",
                    " start: graphics ",
                    " screen: ",
                    " graphics: unity quality ",
                    " saved: graphics level ",
                    " pulse: ",
                    " menu: page Pause (was Closed)",
                    " menu: opened",
                    " menu: page Closed (was Pause)",
                    " menu: closed",
                    " ui: report (a menu opened)",
                    " ui: report (F8)",
                    " ui: document ",
                    "Label#speed",
                    "#page-pause",
                    "  hidden: ",
                    "  style sheets: ",
                }
            )
            {
                StringAssert.Contains(said, log, "the log says '" + said.Trim() + "'");
            }

            StringAssert.DoesNotContain("style sheets: NONE", log, "every screen has its styles");
            StringAssert.DoesNotContain("WITH ERRORS", log, "and they were read without errors");
            StringAssert.DoesNotContain("NO PANEL SETTINGS", log);
            StringAssert.DoesNotContain("theme NONE", log, "the panel has its theme");
        }

        /// <summary>The map shows the important places, says nothing of the plantation and has no way to jump to a place: one marks it and goes there. The
        /// plantation stands in the forest, far from any road.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator TheMapShowsThePlacesTakesHimThereAndKeepsTheSecret()
        {
            WorldMap map = WorldMap.Instance;
            var go = MapTravel.Make();
            var names = Object.FindAnyObjectByType<Idukki.World.MapNames>().Entries;
            yield return OnFoot();
            yield return Tap(Key.M);
            yield return Seconds(0.3f);
            var written = new List<string>();
            map.Root.Query<UnityEngine.UIElements.VisualElement>(className: "mark--important")
                .ForEach(m => written.Add(m.Q<UnityEngine.UIElements.Label>().text));
            foreach (string place in new[] { "Kunnimanikkavu", "Mazhavilchattam", "Kattumadam", "Off-road track" })
            {
                CollectionAssert.Contains(written, place);
            }

            Assert.IsFalse(
                map.Root.Query<UnityEngine.UIElements.Label>(className: "mark__name")
                    .ToList()
                    .Any(l => l.text.Contains("plantation", System.StringComparison.CurrentCultureIgnoreCase)),
                "the map keeps the secret"
            );
            yield return ScreenLook(map.GetComponent<UnityEngine.UIElements.UIDocument>(), "large_map");
            IEnumerator Go(Vector3 at)
            {
                go.Go(at);
                yield return null;
                for (int i = 0; i < 4000 && go.Going; i++)
                {
                    yield return null;
                }

                Assert.IsFalse(go.Going, "he arrives");
                Assert.IsFalse(map.Open);
                yield return Seconds(1.5f);
                Assert.AreEqual(1f, Time.timeScale);
            }
            float Off(Vector3 at) =>
                Vector2.Distance(new Vector2(_player.transform.position.x, _player.transform.position.z), new Vector2(at.x, at.z));
            var secret = names.First(e => e.What == Idukki.World.MapNames.Kind.Hidden);
            var field = new Vector3(secret.At.x, 0f, secret.At.y);
            yield return Go(field);
            Assert.Less(Off(field), 12f);
            Assert.AreEqual(
                Doing.Walking,
                _player.GetComponent<PlayerWalker>().Now,
                $"at {_player.transform.position}, terrain "
                    + $"{Terrain.activeTerrains.Select(t => t.SampleHeight(_player.transform.position) + t.transform.position.y).Max():0.0}"
            );
            float health = _health.Current;
            int plants = 0;
            foreach (Terrain t in Terrain.activeTerrains)
            {
                TerrainData d = t.terrainData;
                foreach (TreeInstance p in d.treeInstances)
                {
                    if (
                        d.treePrototypes[p.prototypeIndex].prefab.name.Contains("Cannabis")
                        && (Vector3.Scale(p.position, d.size) + t.transform.position - _player.transform.position).magnitude < 60f
                    )
                    {
                        plants++;
                    }
                }
            }
            Assert.Greater(plants, 200, "the plants stand there");
            foreach (var roads in Object.FindObjectsByType<Idukki.World.RoadSamples>())
            {
                foreach (Vector3 p in roads.Points)
                {
                    Assert.Greater(Vector2.Distance(new Vector2(p.x, p.z), secret.At), 180f, "no road goes near it");
                }
            }

            Vector3 he = _player.transform.position;
            yield return ShowMe("plantation", he + new Vector3(0f, 2.2f, -3f), he + new Vector3(0f, 1.0f, 8f));
            Transform camp = GameObject.Find("Hidden Plantation").transform;
            yield return ShowMe("plantation_camp", camp.position + new Vector3(3.6f, 1.9f, 4.2f), camp.position + Vector3.up * 0.7f);
            // A house: he stands beside it, not on it. In the jeep: the jeep comes too. Any other spot: just there.
            var house = Idukki.World.House.All.First(h => h.Price == 0);
            yield return Go(house.transform.position);
            Assert.Less(Off(house.transform.position), 22f);
            Assert.Less(_player.transform.position.y - house.Parking.position.y, 2.0f, "not on the roof");
            _player.GetInto(_vehicle);
            Vector3 road = _startPosition;
            yield return Go(road);
            yield return Seconds(1f);
            Assert.AreEqual(PlayerSession.Mode.Driving, _player.Current);
            Assert.Less(Vector3.Distance(_vehicle.transform.position, road), 8f);
            Assert.Greater(_vehicle.transform.up.y, 0.9f);
            Assert.AreEqual(health, _health.Current, 0.5f, "unhurt");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheMapsButtonSetsHimDownWhereHePressed()
        {
            yield return OnFoot();
            WorldMap map = WorldMap.Instance;
            var button = map.Root.Q<UnityEngine.UIElements.Button>("teleport");
            bool Shown() => button.resolvedStyle.visibility == UnityEngine.UIElements.Visibility.Visible;
            map.Show(true);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.IsFalse(Shown(), "no button before a place is pressed");
            Vector3 there = _startPosition + new Vector3(260f, 0f, 190f);
            map.Mark(there);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.IsTrue(Shown(), "the button at the marked place");
            yield return ScreenLook(map.GetComponent<UnityEngine.UIElements.UIDocument>(), "map_teleport");
            WorldMap.Travel();
            MapTravel travel = MapTravel.Make();
            for (int i = 0; i < 4000 && travel.Going; i++)
            {
                yield return null;
            }

            Assert.IsFalse(travel.Going, "he arrives");
            Assert.IsFalse(map.Open);
            Assert.IsNull(WorldMap.Goal, "the mark has done its work");
            yield return Seconds(1f);
            Vector3 he = _player.transform.position;
            Assert.Less(Vector2.Distance(new Vector2(he.x, he.z), new Vector2(there.x, there.z)), 42f);
            Assert.That(
                _player.GetComponent<PlayerWalker>().Now,
                Is.EqualTo(Doing.Walking).Or.EqualTo(Doing.Swimming),
                "on the ground, not falling"
            );
            Assert.AreEqual(0f, _player.GetComponent<HomeLife>().Dark, 0.01f, "the screen is light again");
        }

        // A screen of the game as a picture: Builds/Previews/look_[what].png.
        static IEnumerator ScreenLook(UnityEngine.UIElements.UIDocument screen, string what)
        {
            var target = new RenderTexture(1920, 1080, 24);
            var panel = screen.panelSettings;
            RenderTexture had = panel.targetTexture;
            panel.targetTexture = target;
            for (int i = 0; i < 6; i++)
            {
                yield return null;
            }

            RenderTexture.active = target;
            var shot = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            shot.Apply();
            RenderTexture.active = null;
            panel.targetTexture = had;
            string dir = System.IO.Path.Combine("Builds", "Previews");
            System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "look_" + what + ".png"), shot.EncodeToPNG());
            Object.DestroyImmediate(shot);
            target.Release();
            yield return null;
        }

        /// <summary>The graphics level holds for squares of the world that arrive after it was chosen (they did not get it once, and Extra Low drew trees to
        /// five kilometres).</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator TheGraphicsLevelReachesSquaresThatComeLater()
        {
            var levels = Idukki.Rendering.QualityLevels.Instance;
            Assert.IsTrue(levels, "the levels are at work");
            int before = (int)levels.Current;
            int saved = PlayerPrefs.GetInt("Idukki.Quality", -1);
            var world = Idukki.World.WorldStreamer.Instance;
            void All(string when)
            {
                Terrain[] all = Terrain.activeTerrains;
                Assert.IsNotEmpty(all);
                foreach (Terrain t in all)
                {
                    Assert.AreEqual(0f, t.detailObjectDistance, $"grass is off on {t.name}, {when}");
                    Assert.LessOrEqual(t.treeDistance, 1200f, $"trees on {t.name}, {when}");
                }
            }
            try
            {
                levels.Choose(0);
                yield return Seconds(0.2f);
                All("here");
                var far = Object
                    .FindObjectsByType<Idukki.World.WorldPlace>()
                    .Where(w => world.Exists(w.transform.position) && !world.IsLoaded(w.transform.position))
                    .OrderBy(w => Vector3.Distance(w.transform.position, _startPosition))
                    .First();
                Rigidbody body = _jeep.GetComponent<Rigidbody>();
                _jeep.Teleport(far.transform.position + Vector3.up * 400f, Quaternion.identity);
                yield return Frame();
                body.isKinematic = true;
                yield return Settled();
                Assert.IsTrue(world.IsLoaded(far.transform.position));
                yield return Seconds(0.2f);
                All("in another square");
                body.isKinematic = false;
            }
            finally
            {
                levels.Choose(before);
                if (saved < 0)
                {
                    PlayerPrefs.DeleteKey("Idukki.Quality");
                }
            } // the tests after this one count on the level they started with
        }
    }
}
