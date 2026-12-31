using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Idukki.Player;
using Idukki.UI;
using Idukki.Vehicles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using StringComparison = System.StringComparison;

namespace Idukki.Tests.Play
{
    public sealed partial class DrivingPlayTests
    {
        [UnityTest, Timeout(600000)]
        public IEnumerator OtherVehiclesDriveAboutKeepLeftAndDoNotCrash()
        {
            Transform yard = Idukki.World.House.All.First(h => h.Price == 0).Parking;
            _vehicle.Teleport(yard.position, yard.rotation);
            var traffic = Idukki.World.Traffic.Instance;
            traffic.On = true;
            yield return Seconds(8f);
            Assert.GreaterOrEqual(traffic.Vehicles.Count, 5, "vehicles on the road");
            var gone = new Dictionary<TrafficDriver, float>();
            var was = new Dictionary<TrafficDriver, Vector3>();
            float worst = 0f;
            int samples = 0;
            int off = 0;
            int over = 0;
            int stuck = 0;
            string log = "";
            for (int i = 0; i < 60 * FramesPerSecond; i++)
            {
                yield return Frame();
                if (i % 10 != 0)
                {
                    continue;
                }

                foreach (TrafficDriver t in traffic.Vehicles)
                {
                    if (!t)
                    {
                        continue;
                    }

                    Vector3 at = t.transform.position;
                    if (was.TryGetValue(t, out Vector3 before) && Vector3.Distance(at, before) < 8f)
                    {
                        gone[t] = gone.GetValueOrDefault(t) + Vector3.Distance(at, before);
                    }

                    was[t] = at;
                    samples++;
                    worst = Mathf.Max(worst, t.OffLine);
                    if (t.OffLine > 1.4f)
                    {
                        off++;
                        if (log.Length < 2500 && off % 6 == 1)
                        {
                            log += t.name + " " + t.State + "; ";
                        }
                    }
                    if (t.transform.up.y < 0.6f)
                    {
                        over++;
                    }

                    if (t.StuckFor > 15f)
                    {
                        stuck++;
                        if (log.Length < 1500 && i % 100 == 0)
                        {
                            log += $"{t.name} stuck at {at:0}; ";
                        }
                    }
                }
            }
            traffic.On = false;
            string told = $"{samples} looks, worst {worst:0.0} m off its line, {off} off, {over} overturned, {stuck} stuck; {log}";
            Debug.Log("TRAFFIC " + told + string.Join(" ", gone.Values.Select(g => g.ToString("0", CultureInfo.InvariantCulture))));
            Assert.Greater(gone.Values.Average(), 200f, "they get about: metres in a minute, on average. " + told);
            Assert.Less(over / (float)samples, 0.01f, told);
            Assert.Less(off / (float)samples, 0.08f, told);
            Assert.Less(stuck / (float)samples, 0.1f, told);
        }

        // ---- Vehicles.

        [UnityTest]
        public IEnumerator ACrashDentsAndABadOneBurnsExplodesAndHeWakesAtHome()
        {
            VehicleDamage damage = _vehicle.GetComponent<VehicleDamage>();
            Assert.IsNotNull(damage);
            damage.Repair();
            Rigidbody body = _vehicle.GetComponent<Rigidbody>();
            Vector3 high = _startPosition + Vector3.up * 60f;
            GameObject floor = Platform(high, new Vector3(40f, 1f, 120f));
            GameObject wall = Platform(high + new Vector3(0f, 4f, 40f), new Vector3(30f, 4f, 2f));
            // Settings: off means nothing happens to it.
            Idukki.Core.GameSettings.VehicleDamage = false;
            _vehicle.Teleport(high + new Vector3(0f, 0.6f, 35f), Quaternion.identity);
            yield return Seconds(1f);
            body.linearVelocity = Vector3.forward * 14f;
            yield return Seconds(2f);
            Assert.AreEqual(VehicleDamage.Full, damage.Health, "with damage off it shrugs it off");
            Assert.AreEqual(0f, damage.DeepestSoFar);
            Idukki.Core.GameSettings.VehicleDamage = true;
            _health.Restore();
            // A knock at 25 km/h: a dent, and it still drives.
            _vehicle.Teleport(high + new Vector3(0f, 0.6f, 36f), Quaternion.identity);
            yield return Seconds(1f);
            body.linearVelocity = Vector3.forward * 7.5f;
            yield return Seconds(2.5f);
            Assert.That(damage.Health, Is.InRange(60f, 97f), "a knock at 25 km/h");
            Assert.That(damage.DeepestSoFar, Is.InRange(0.03f, 0.25f), "leaves a dent, in metres");
            Assert.IsFalse(damage.OnFire);
            Assert.Greater(damage.Power, 0.7f);
            _health.Restore();
            _vehicle.Teleport(high + new Vector3(0f, 0.6f, -40f), Quaternion.identity);
            yield return Seconds(1f);
            Crashed(_vehicle, "dent");
            Hold(Key.W);
            yield return Seconds(4f);
            Hold();
            Assert.Greater(_vehicle.SpeedKmh, 15f, "it still drives");
            // Again and again at speed: smoke, fire, and the tank.
            for (int i = 0; i < 9 && !damage.OnFire; i++)
            {
                _vehicle.Teleport(high + new Vector3(0f, 0.6f, 35f), Quaternion.identity);
                yield return Seconds(1f);
                body.linearVelocity = Vector3.forward * 11f;
                yield return Seconds(1.2f);
                if (!damage.OnFire)
                {
                    _health.Restore();
                }
            } // slow enough that he is not knocked out himself
            Assert.IsTrue(damage.OnFire, "it burns");
            Assert.IsTrue(damage.GlassBroken);
            Assert.AreEqual(0f, damage.Power);
            Object.Destroy(wall);
            yield return Seconds(3f);
            Crashed(_vehicle, "burning");
            bool blew = false;
            void Blew(VehicleDamage d) => blew |= d == damage;
            VehicleDamage.Exploded += Blew;
            for (int i = 0; i < 14 * FramesPerSecond && !blew; i++)
            {
                yield return Frame();
            }

            VehicleDamage.Exploded -= Blew;
            Assert.IsTrue(blew, "and explodes within seconds");
            Assert.IsTrue(damage.Wrecked);
            Assert.IsTrue(_health.IsDown, "with him in it");
            for (int i = 0; i < 14; i++)
            {
                yield return Frame();
            }

            Crashed(_vehicle, "exploding");
            for (int i = 0; i < 60; i++)
            {
                yield return Frame();
            }

            Crashed(_vehicle, "wreck");
            for (int i = 0; i < 10 * FramesPerSecond && _health.IsDown; i++)
            {
                yield return Frame();
            }

            yield return Seconds(0.5f);
            var home = Idukki.World.House.All.First(h => h.Price == 0);
            Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current, "he wakes");
            Assert.Less(Vector3.Distance(_player.transform.position, home.Outside.position), 5f, "at home");
            Assert.Less(Vector3.Distance(_vehicle.transform.position, home.Parking.position), 2f, "with his jeep in the yard");
            Assert.AreEqual(VehicleDamage.Full, damage.Health, "repaired");
            Assert.IsFalse(damage.Wrecked);
            Object.Destroy(floor);
            _player.GetInto(_vehicle);
        }

        // A look at anything: Builds/Previews/look_[what].png.
        static void Look(string what, Vector3 from, Vector3 to)
        {
            var eye = new GameObject("Eye").AddComponent<Camera>();
            eye.farClipPlane = 900f;
            eye.fieldOfView = 45f;
            eye.nearClipPlane = 0.05f;
            var target = new RenderTexture(1280, 720, 24);
            eye.targetTexture = target;
            eye.transform.position = from;
            eye.transform.LookAt(to);
            eye.Render();
            RenderTexture.active = target;
            var shot = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            shot.Apply();
            RenderTexture.active = null;
            string dir = System.IO.Path.Combine("Builds", "Previews");
            System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "look_" + what + ".png"), shot.EncodeToPNG());
            eye.targetTexture = null;
            Object.DestroyImmediate(eye.gameObject);
            target.Release();
        }

        // A look at a damaged vehicle: Builds/Previews/damage_[what].png.
        static void Crashed(VehicleController vehicle, string what)
        {
            var eye = new GameObject("Eye").AddComponent<Camera>();
            eye.farClipPlane = 900f;
            const int w = 1280;
            const int h = 720;
            var target = new RenderTexture(w, h, 24);
            eye.targetTexture = target;
            eye.fieldOfView = 45f;
            Vector3 at = vehicle.transform.position;
            eye.transform.position =
                at
                + (
                    what.StartsWith("dent", StringComparison.Ordinal)
                        ? vehicle.transform.right * 3.2f + vehicle.transform.forward * 4.2f + Vector3.up * 1.3f
                        : vehicle.transform.right * 7f + vehicle.transform.forward * 5f + Vector3.up * 1.8f
                );
            eye.transform.LookAt(at + Vector3.up * 0.9f);
            eye.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(w, h, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = null;
            System.IO.Directory.CreateDirectory("Builds/Previews");
            System.IO.File.WriteAllBytes($"Builds/Previews/damage_{what}.png", picture.EncodeToPNG());
            Object.Destroy(eye.gameObject);
            Object.Destroy(target);
            Object.Destroy(picture);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator APassengerIsPickedUpCarriedAndPays()
        {
            var work = _player.GetComponent<FareWork>();
            int money = Idukki.Core.SaveGame.Current.Money;
            Assert.AreEqual(FareWork.Stage.Off, work.Now);
            Assert.AreEqual(30, FareWork.FareFor(900f, false));
            Assert.AreEqual(60, FareWork.FareFor(3500f, false));
            Assert.AreEqual(33, FareWork.Paid(30, 0));
            Assert.AreEqual(15, FareWork.Paid(30, 9), "never under half");
            yield return Tap(Key.T);
            for (int i = 0; i < 250 && work.Now != FareWork.Stage.ToPassenger; i++)
            {
                yield return Frame();
            }

            Assert.AreEqual(FareWork.Stage.ToPassenger, work.Now, "somebody wants a ride");
            var passenger = work.Passenger;
            Assert.IsFalse(passenger.IsChild);
            Assert.IsNotNull(WorldMap.Goal, "he is marked on the map");
            var road = Idukki.World.RoadGraph.Instance;
            void Put(Vector3 near)
            {
                int at = Idukki.World.Route.Nearest(road, near);
                var on = new List<int>();
                road.Next(at, on);
                Vector3 way = on.Count > 0 ? road.Point(on[0]) - road.Point(at) : Vector3.forward;
                way.y = 0f;
                _vehicle.Teleport(road.Point(at) + Vector3.up * 0.7f, Quaternion.LookRotation(way));
            }
            Put(passenger.transform.position);
            for (int i = 0; i < 700 && work.Now != FareWork.Stage.Carrying; i++)
            {
                yield return Frame();
            }

            Assert.AreEqual(FareWork.Stage.Carrying, work.Now, "he gets in");
            Assert.AreSame(_vehicle.transform, passenger.transform.parent, "and sits in the jeep");
            Assert.IsNotEmpty(work.DestinationName);
            Assert.GreaterOrEqual(work.Fare, 48);
            yield return Seconds(0.5f);
            Transform car = _vehicle.transform;
            {
                Transform dial = _vehicle.GetComponentInChildren<Dial>().transform;
                Look("dial", dial.position - dial.forward * 0.16f, dial.position);
            }
            Look("passenger", car.TransformPoint(new Vector3(-1.6f, 1.5f, 3.2f)), car.TransformPoint(new Vector3(0f, 0.7f, -0.2f)));
            Put(work.Destination);
            for (int i = 0; i < 400 && work.Now == FareWork.Stage.Carrying; i++)
            {
                yield return Frame();
            }

            Assert.AreEqual(FareWork.Stage.Looking, work.Now, "he gets down");
            Assert.Greater(Idukki.Core.SaveGame.Current.Money, money + 20, "and pays");
            Assert.IsNull(passenger.transform.parent);
            yield return Tap(Key.T);
            Assert.AreEqual(FareWork.Stage.Off, work.Now);
            Idukki.Core.SaveGame.Current.Money = money;
        }
    }
}
