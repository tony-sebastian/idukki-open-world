using System.Collections;
using System.Linq;
using Idukki.Life;
using Idukki.People;
using Idukki.World;
using NUnit.Framework;
using OpenWorld.People;
using OpenWorld.Player;
using OpenWorld.Vehicles;
using OpenWorld.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Idukki.Tests.Play
{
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
            yield return PicturesOfTheWeather(weather);
            Assert.AreEqual(1f, weather.Wet, 0.01f);
            Assert.Less(Weather.Hold, 0.85f, "a wet road holds less");
            Assert.Greater(RenderSettings.fogDensity, haze * 3f);
            Assert.Less(RenderSettings.sun.intensity, sun * 0.5f);
            Assert.IsTrue(weather.GetComponentsInChildren<AudioSource>().Any(s => s.isPlaying && s.volume > 0.1f), "rain is heard");
            yield return OnFoot();
            yield return UmbrellasGoUpAndDown(weather);
            Assert.AreEqual(haze, RenderSettings.fogDensity, haze * 0.01f);
            Assert.AreEqual(sun, RenderSettings.sun.intensity, 0.01f);
        }

        // Clear, mist, rain and last the downpour, which stays.
        static IEnumerator PicturesOfTheWeather(Weather weather)
        {
            Vector3 on = _startRotation * Vector3.forward;
            Vector3 eye = _startPosition - on * 9f + Vector3.up * 2.2f;
            Vector3 at = _startPosition + on * 25f + Vector3.up * 1.2f;
            yield return ShowMe("weather_clear", eye, at);
            foreach (
                (Weather.Kind kind, string name, float wait) in new[]
                {
                    (Weather.Kind.Mist, "mist", 0.4f),
                    (Weather.Kind.Rain, "rain", 0.6f),
                    (Weather.Kind.Downpour, "downpour", 1.5f),
                }
            )
            {
                weather.Set(kind, true, true);
                yield return Seconds(wait);
                yield return ShowMe("weather_" + name, eye, at);
            }
        }

        IEnumerator UmbrellasGoUpAndDown(Weather weather)
        {
            Vector3 on = _startRotation * Vector3.forward;
            Vector3 road = _startPosition + on * 22f;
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

            Vector3 she = one.transform.position;
            yield return ShowMe("umbrellas", she - on * 3.4f + Vector3.up * 1.6f, she + Vector3.up * 1.2f);
            weather.Set(Weather.Kind.Clear, true, true);
            yield return Seconds(18f); // each in his own time
            Assert.Less(one.GetComponent<Umbrella>().Open, 0.05f, "down again");
            Assert.IsTrue(one.GetComponent<Umbrella>().Shown, "and in her hand");
            Object.Destroy(one.gameObject);
            Object.Destroy(two.gameObject);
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
            yield return TheStickReachesTheHideAndIsLifted(leader, feast.Town);
            yield return PicturesOfTheFestival(heart, front, drummers[3].transform.right, leader.transform.position);
            feast.Hold(false);
        }

        static IEnumerator TheStickReachesTheHideAndIsLifted(Drummer leader, string town)
        {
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
                strokes += !down && gap < 0.05f ? 1 : 0;
                down = gap < 0.05f || (down && gap <= 0.07f);
            }

            Debug.Log($"IDUKKI_FESTIVAL_TEST {town}: stick {low:0.000} to {high:0.000} m over the hide, {strokes} strokes in 6 s");
            Assert.Greater(low, -0.03f, "the stick goes into the drum");
            Assert.Less(low, 0.05f, "it reaches the hide");
            Assert.Greater(high, 0.08f, "it is lifted");
            Assert.Greater(strokes, 5, "it keeps striking");
        }

        static IEnumerator PicturesOfTheFestival(Vector3 heart, Vector3 front, Vector3 right, Vector3 leader)
        {
            Vector3 up = Vector3.up;
            yield return ShowMe("festival_troupe", heart + front * 6.5f + right * 2.5f + up * 1.9f, heart + up * 1.0f);
            yield return ShowMe("festival_drummer", leader + front * 1.9f + right * 0.9f + up * 1.5f, leader + up * 1.05f);
            yield return ShowMe("festival_listeners", heart - front * 1.2f + up * 2.6f - right * 4.5f, heart + front * 9f + up * 0.8f);
            yield return ShowMe("festival_road", heart + front * 4f - right * 26f + up * 2.2f, heart + front * 4f + up * 2.6f);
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
            yield return PicturesOfTheHours(day);
            yield return PicturesOfTheTownAtNight(day);
            Debug.Log(
                $"IDUKKI_NIGHT sun {noon:0.00} -> {sun.intensity:0.00}, sky {sky:0.00} -> "
                    + $"{RenderSettings.ambientSkyColor.grayscale:0.000}, {NightLights.Instance.Burning} lights burning of "
                    + $"{StreetLamp.All.Count} street lamps and {Shop.All.Count} shops"
            );
            Assert.Less(sun.intensity, noon * 0.45f, "only the moon");
            Assert.Less(RenderSettings.ambientSkyColor.grayscale, sky * 0.36f, "a dark sky");
            Assert.Greater(sun.transform.forward.y, -1.01f);
            Assert.Less(sun.transform.forward.y, 0f, "the moon shines down");
            Assert.Greater(NightLights.Instance.Burning, 0, "lamps by the road or in shops");
            yield return HisLampsObeyTheSwitch(lamps);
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

        IEnumerator HisLampsObeyTheSwitch(Headlamps lamps)
        {
            Assert.IsTrue(lamps.On, "his lamps came on by themselves");
            Assert.AreEqual(2, lamps.Beams.Count(b => b.enabled), "and each throws its own light on the road (P-0116)");
            yield return Tap(Key.L);
            yield return Seconds(0.3f);
            Assert.IsFalse(lamps.On, "switched off");
            yield return Tap(Key.L);
            yield return Seconds(0.3f);
            Assert.IsTrue(lamps.On, "and on");
        }

        IEnumerator PicturesOfTheHours(Daylight day)
        {
            Vector3 car = _vehicle.transform.position;
            Vector3 front = _vehicle.transform.forward;
            Vector3 right = _vehicle.transform.right;
            Vector3 high = car + Vector3.up * 9f;
            foreach (float hour in new[] { 6.5f, 7.0f, 17.3f, 18.3f, 18.8f, 23f })
            {
                day.Hold(hour);
                yield return Seconds(hour > 18f ? 5f : 1.5f);
                string name = $"day_{hour * 10:000}_";
                yield return ShowMe(name + "street", car - front * 7f + Vector3.up * 2.4f, car + front * 14f + Vector3.up * 1.2f);
                Vector3 light = hour is > 18.6f or < 5f ? Daylight.MoonAt(hour) : Daylight.SunAt(hour);
                yield return ShowMe(name + "sun", high, high + light * 10f + Vector3.down * (hour is > 8f and < 17f ? 4f : 0f));
                yield return ShowMe(name + "front", car + front * 9f + right * 2.5f + Vector3.up * 1.6f, car + Vector3.up * 0.6f);
            }
        }

        // The nearest street lamp, seen from the road and from above, and the hills round it. He is back where he stood afterwards, at eleven at night.
        IEnumerator PicturesOfTheTownAtNight(Daylight day)
        {
            Vector3 car = _vehicle.transform.position;
            Vector3 front = _vehicle.transform.forward;
            Transform lamp = StreetLamp.All.OrderBy(l => (l.transform.position - car).sqrMagnitude).First().transform;
            Vector3 over = lamp.forward;
            Vector3 along = Vector3.Cross(Vector3.up, over);
            _vehicle.Teleport(lamp.position + over * 3f - along * 16f + Vector3.up * 0.8f, Quaternion.LookRotation(along));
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
    }
}
