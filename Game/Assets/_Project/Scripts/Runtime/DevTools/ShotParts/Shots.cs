using System.Collections;
using System.IO;
using UnityEngine;

namespace Idukki.DevTools
{
    /// <summary>Takes a picture of the screen and saves it into the folder of this round.</summary>
    sealed class Shots
    {
        /// <summary>So many pictures let a vehicle drop onto its suspension and textures finish streaming.</summary>
        public const int Settled = 45;

        readonly string _folder;

        public Shots(string folder)
        {
            _folder = folder;
            Directory.CreateDirectory(folder);
        }

        /// <param name="after">So many pictures go by first.</param>
        public IEnumerator Take(string name, int after)
        {
            for (int f = 0; f < after; f++)
            {
                yield return null;
            }

            yield return new WaitForEndOfFrame();
            Texture2D picture = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(_folder, name + ".png"), picture.EncodeToPNG());
            Object.Destroy(picture);
        }
    }
}
