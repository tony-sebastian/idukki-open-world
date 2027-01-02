using System.Collections;
using System.Linq;
using Idukki.Player;
using NUnit.Framework;
using OpenWorld.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Idukki.Tests.Play
{
    public sealed partial class DrivingPlayTests
    {
        static string _start = "not run";

        // Only possible once, before anything else has happened: what a player sees when the game starts. Judged by the test below.
        IEnumerator HeComesOutOfHisHouse()
        {
            for (int i = 0; i < 40; i++)
            {
                yield return Frame(); // he stands once the ground under him is there
            }

            var house = Idukki.World.House.All.First(h => h.Price == 0);
            var walker = _player.GetComponent<PlayerWalker>();
            _start = "";
            float open = 0f;
            HeStandsInHisRoom(house, walker);
            yield return Tap(Key.E);
            yield return Seconds(1f);
            walker.WalkTo(house.Outside.position);
            for (int i = 0; i < 6 * FramesPerSecond && walker.WalkingByHimself; i++)
            {
                yield return Frame();
                open = Mathf.Max(open, house.DoorOpen);
            }
            Vector3 left = _player.transform.position - house.Outside.position;
            if (new Vector2(left.x, left.z).magnitude > 0.5f || Mathf.Abs(left.y) > 0.3f)
            {
                _start += $"he ends up {left} from the veranda; ";
            }

            if (open < 0.95f)
            {
                _start += $"the door opened only {open:0.00}; ";
            }

            float jeep = Vector3.Distance(_jeep.transform.position, _player.transform.position);
            if (jeep > 14f)
            {
                _start += $"his jeep is {jeep:0} m away; ";
            }

            if (_jeep.transform.up.y < 0.97f)
            {
                _start += "his jeep does not stand level; ";
            }

            yield return HeWalksOutThroughTheGateway(house, walker);
        }

        void HeStandsInHisRoom(Idukki.World.House house, PlayerWalker walker)
        {
            if (_player.Current != PlayerSession.Mode.OnFoot)
            {
                _start += "he does not start on foot; ";
            }

            if (Vector3.Distance(_player.transform.position, house.Inside.position) > 0.6f)
            {
                _start += "he does not start inside his door; ";
            }

            if (walker.WalkingByHimself || house.DoorOpen > 0f)
            {
                _start += "he is not left to open the door himself; ";
            }

            if (_player.GetComponent<HomeLife>().Offer != "Open the door")
            {
                _start += "the door is not offered to him; ";
            }
        }

        // Down the steps and out through the gateway on foot.
        IEnumerator HeWalksOutThroughTheGateway(Idukki.World.House house, PlayerWalker walker)
        {
            walker.WalkTo(house.transform.TransformPoint(new Vector3(-1.7f, 0f, 7.5f)));
            while (walker.WalkingByHimself)
            {
                yield return Frame();
            }

            walker.WalkTo(house.transform.TransformPoint(new Vector3(0f, 0f, 10.5f)));
            while (walker.WalkingByHimself)
            {
                yield return Frame();
            }

            Vector3 yard = house.transform.InverseTransformPoint(_player.transform.position);
            if (yard.z < 9.5f || Mathf.Abs(yard.y) > 0.35f)
            {
                _start += $"he cannot walk down into the yard, he is at {yard}; ";
            }
        }

        [UnityTest]
        public IEnumerator TheGameStartsInHisRoomAndHeOpensTheDoorHimself()
        {
            yield return null;
            Assert.IsEmpty(_start);
        }

        [UnityTest]
        public IEnumerator HeDrivesOutOfTheYardOntoTheRoad()
        {
            var house = Idukki.World.House.All.First(h => h.Price == 0);
            _vehicle.Teleport(house.Parking.position, house.Parking.rotation);
            yield return Seconds(1f);
            Hold(Key.W);
            for (int i = 0; i < 6 * FramesPerSecond && house.transform.InverseTransformPoint(_vehicle.transform.position).z < 14.5f; i++)
            {
                yield return Frame();
            }

            Hold(Key.Space);
            yield return Seconds(1.5f);
            Hold();
            Vector3 at = house.transform.InverseTransformPoint(_vehicle.transform.position);
            Assert.Greater(at.z, 12.5f, "through the gateway");
            Assert.Greater(_vehicle.transform.up.y, 0.9f, "upright");
            Assert.AreEqual(PlayerHealth.Max, _health.Current, 0.5f, "without hitting anything");
        }
    }
}
