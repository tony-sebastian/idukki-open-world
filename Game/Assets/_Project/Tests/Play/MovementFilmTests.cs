using System;
using System.Collections;
using Idukki.People;
using NUnit.Framework;
using OpenWorld.World;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Idukki.Tests.Play
{
    /// <summary>
    /// Films of how he moves, always the same list of things done with the real keys, on a floor with a line every metre, in the village and through his own
    /// eyes, and with them where every bone was in every frame. For judging by eye and by
    /// Tools/dev/measure_motion.py (docs/CHARACTERS.md, "Measuring a movement"). The first of them is the baseline that every later one is shown beside.
    /// </summary>
    public sealed partial class DrivingPlayTests
    {
        static string Asked(string name) => Environment.GetEnvironmentVariable(name) ?? "";

        [UnityTest, Explicit, Timeout(3000000)]
        public IEnumerator FilmOfHowHeMoves()
        {
            if (Asked("IDUKKI_MUNDU") == "down")
            {
                foreach (Mundu worn in Object.FindObjectsByType<Mundu>())
                {
                    worn.Wear(false); // filmed with the mundu let down
                }
            }

            if (Asked("IDUKKI_WEATHER") is { Length: > 0 } sky && Weather.Instance)
            {
                Weather.Instance.Set(Enum.Parse<Weather.Kind>(sky), true, true); // for the wind in his clothes
            }

            string label = Asked("IDUKKI_FILM") is { Length: > 0 } asked ? asked : "now";
            yield return OnFoot();
            var film = new MovementFilm(this, $"Builds/Previews/move/{label}/", Asked("IDUKKI_SCENES"));
            yield return film.Everything();
            film.Dispose();
        }
    }
}
