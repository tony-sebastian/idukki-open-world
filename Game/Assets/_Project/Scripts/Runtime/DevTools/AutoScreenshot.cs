using System;
using System.Collections;
using Idukki.World;
using UnityEngine;

namespace Idukki.DevTools
{
    /// <summary>
    /// Build verification: start the game with  -idukki-shot &lt;folder&gt;  and it goes a round of the game by itself, saves pictures of it into that folder,
    /// and quits.
    /// This is how a build is checked on a machine with nobody at the keyboard (see docs/BUILD.md). It does nothing without the argument. What it goes to and
    /// what is pictured there is in ShotParts, one part for each stop.
    /// </summary>
    public sealed class AutoScreenshot : MonoBehaviour
    {
        const string Asked = "-idukki-shot";

        string _folder;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, Asked);
            if (i < 0 || i + 1 >= args.Length)
            {
                return;
            }

            new GameObject("Auto Screenshot").AddComponent<AutoScreenshot>()._folder = args[i + 1];
        }

        IEnumerator Start()
        {
            while (WorldStreamer.Instance && !WorldStreamer.Instance.Ready)
            {
                yield return null;
            }

            var shots = new Shots(_folder);
            var round = new RoundOfTheGame();
            yield return ShotsOfDriving.Take(shots, round);
            yield return ShotsOfBirds.Take(shots, round);
            yield return ShotsOfDriving.TakeTheDriver(shots, round);
            yield return ShotsOfScreens.TakeTheMap(shots);
            yield return ShotsOfScreens.TakeHimHurt(shots, round);
            yield return ShotsOfPeople.Take(shots, round);
            yield return ShotsOfAnAuto.Take(shots, round);
            yield return ShotsOfPlaces.Take(shots, round);
            yield return ShotsOfScreens.TakeTheMenu(shots);
            Debug.Log("IDUKKI_SHOT_OK " + _folder);
            Application.Quit(0);
        }
    }
}
