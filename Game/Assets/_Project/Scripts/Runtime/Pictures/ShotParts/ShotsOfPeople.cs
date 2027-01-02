using System.Collections;
using System.Linq;
using Idukki.Player;
using OpenWorld.Cameras;
using OpenWorld.People;
using OpenWorld.Player;
using UnityEngine;

namespace Idukki.Pictures
{
    /// <summary>Him on foot beside the vehicle, face on, and somebody who lives here: the driver waiting by the auto near the start, with his answer on the
    /// screen.</summary>
    static class ShotsOfPeople
    {
        public static IEnumerator Take(Shots shots, RoundOfTheGame round)
        {
            if (!round.He || !round.He.GetOut())
            {
                yield break;
            }

            yield return shots.Take("player_onfoot", 12);
            var foot = Object.FindAnyObjectByType<OnFootCamera>();
            if (foot)
            {
                yield return TakeThem(shots, round.He, foot);
            }

            round.He.GetIn(true);
        }

        static IEnumerator TakeThem(Shots shots, PlayerSession he, OnFootCamera foot)
        {
            using var lens = new Lens(foot);
            lens.Look(he.transform, new Vector3(0.9f, 1.25f, 2.3f), new Vector3(0f, 0.95f, 0f), 42f);
            yield return shots.Take("player_person", 4);

            Person local = Person.All.LastOrDefault(p => p.name.Contains("start"));
            if (!local || !he.TryGetComponent(out Talk talk))
            {
                yield break;
            }

            Vector3 beside = local.transform.position - local.transform.right * 1.7f;
            float heading = Quaternion.LookRotation(local.transform.position - beside).eulerAngles.y;
            he.GetComponent<PlayerWalker>().Teleport(beside + Vector3.up * 0.1f, heading);
            for (int f = 0; f < 14; f++)
            {
                yield return null;
            }

            talk.Speak(local);
            lens.Look(local.transform, new Vector3(1.9f, 1.45f, 3.3f), new Vector3(-0.5f, 1.0f, 0f), 46f);
            yield return shots.Take("player_people", 4);
        }
    }
}
