using System.Collections;
using System.Linq;
using Idukki.Nature;
using UnityEngine;

namespace Idukki.Pictures
{
    /// <summary>The nearest bird in the sky through a long lens, and the same patch of sky as the eye sees it.</summary>
    static class ShotsOfBirds
    {
        const float OutThroughTheRoof = 4.5f; // the last view was from the driver's seat
        const float HalfABird = 2.2f;

        public static IEnumerator Take(Shots shots, RoundOfTheGame round)
        {
            BirdLife sky = BirdLife.Instance;
            if (!sky || !round.Road)
            {
                yield break;
            }

            for (int f = 0; f < 40; f++)
            {
                yield return null; // lets a party set off
            }

            Vector3 eye = round.Road.transform.position;
            Transform nearest = sky.Birds().Select(b => b.body).OrderBy(b => Vector3.Distance(b.position, eye)).FirstOrDefault();
            if (!nearest)
            {
                yield break;
            }

            float away = Mathf.Max(5f, Vector3.Distance(nearest.position, eye));
            using var lens = new Lens(round.Road);
            lens.Rise(OutThroughTheRoof);
            yield return Look(
                shots,
                lens,
                nearest,
                "player_bird",
                Mathf.Clamp(Mathf.Atan(HalfABird / away) * Mathf.Rad2Deg * 2f, 1.2f, 30f)
            );
            yield return Look(shots, lens, nearest, "player_sky", 50f);
        }

        static IEnumerator Look(Shots shots, Lens lens, Transform bird, string name, float angle)
        {
            lens.Look(bird.position, angle);
            yield return null;
            lens.Look(bird.position, angle);
            yield return shots.Take(name, 0);
        }
    }
}
