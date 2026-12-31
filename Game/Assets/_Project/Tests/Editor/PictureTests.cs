using System.Collections;
using System.Collections.Generic;
using System.IO;
using Idukki.Editor.Build;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace Idukki.Tests
{
    /// <summary>
    /// The picture check: the standard views are drawn and compared with approved pictures kept in the repository. It is loose on
    /// purpose. It fails when the render is broken (black, washed out, magenta, a different scene), not when a tree moves. After a
    /// change that is meant to alter the look: Idukki > Build > Approve Pictures, look at them, commit them.
    /// </summary>
    public sealed class PictureTests
    {
        static Dictionary<string, PictureStats> _now;

        [UnitySetUp]
        public IEnumerator RenderOnce()
        {
            if (_now != null)
            {
                yield break;
            }

            Assert.IsNotEmpty(EditorBuildSettings.scenes, "No scene in the build list: import the world first.");
            Idukki.Editor.World.WorldScenes.OpenStart();
            for (int i = 0; i < 8; i++)
            {
                EditorApplication.QueuePlayerLoopUpdate();
                yield return null;
            } // let terrain and textures arrive
            _now = new Dictionary<string, PictureStats>();
            Directory.CreateDirectory(PreviewCapture.PreviewFolder);
            foreach (
                (string name, Texture2D picture) in PreviewCapture.RenderStandardViews(
                    PreviewCapture.CheckWidth,
                    PreviewCapture.CheckHeight,
                    PreviewCapture.CheckedViews
                )
            )
            {
                _now[name] = new PictureStats(picture);
                File.WriteAllBytes(Path.Combine(PreviewCapture.PreviewFolder, "picture_" + name + ".jpg"), picture.EncodeToJPG(85)); // kept for whoever has to look at a failure
                Object.DestroyImmediate(picture);
            }
        }

        [UnityTest]
        public IEnumerator NoViewIsBlackWashedOutOrMissingAShader()
        {
            var faults = new List<string>();
            foreach (KeyValuePair<string, PictureStats> view in _now)
            {
                string fault = view.Value.Fault();
                if (fault.Length > 0)
                {
                    faults.Add(view.Key + ": " + fault);
                }
            }
            Assert.IsEmpty(faults, string.Join("; ", faults));
            yield break;
        }

        [UnityTest]
        public IEnumerator EveryViewStillLooksLikeItsApprovedPicture()
        {
            var differences = new List<string>();
            foreach (string name in PreviewCapture.CheckedViews)
            {
                string file = Path.Combine(PreviewCapture.ApprovedFolder, name + ".jpg");
                Assert.IsTrue(
                    File.Exists(file),
                    "No approved picture for the "
                        + name
                        + " view: run Idukki > Build > Approve Pictures and commit Game/TestData/ApprovedPictures."
                );
                var approved = new Texture2D(2, 2);
                approved.LoadImage(File.ReadAllBytes(file));
                string difference = _now[name].DifferenceFrom(new PictureStats(approved));
                Object.DestroyImmediate(approved);
                if (difference.Length > 0)
                {
                    differences.Add(name + ": " + difference);
                }
            }
            Assert.IsEmpty(
                differences,
                string.Join("; ", differences)
                    + ". See Builds/Previews/picture_*.jpg. If the change was intended, approve the new pictures."
            );
            yield break;
        }

        // The measuring itself: it must tell broken from fine.
        static Color32[] Fill(int n, System.Func<int, Color32> at)
        {
            var px = new Color32[n];
            for (int i = 0; i < n; i++)
            {
                px[i] = at(i);
            }

            return px;
        }

        [Test]
        public void ABlackPictureIsAFault() =>
            Assert.IsNotEmpty(new PictureStats(Fill(64 * 36, _ => new Color32(0, 0, 0, 255)), 64, 36).Fault());

        [Test]
        public void AMagentaPictureIsAFault() =>
            StringAssert.Contains(
                "magenta",
                new PictureStats(
                    Fill(64 * 36, i => i % 3 == 0 ? new Color32(255, 0, 255, 255) : new Color32(90, 120, 60, 255)),
                    64,
                    36
                ).Fault()
            );

        [Test]
        public void ALandscapeIsNotAFaultAndMatchesItself()
        {
            var sky = new Color32(150, 180, 220, 255);
            var land = new Color32(60, 90, 40, 255);
            var a = new PictureStats(Fill(64 * 36, i => i / 64 >= 18 ? sky : land), 64, 36); // row 0 is the bottom of a Unity picture
            Assert.IsEmpty(a.Fault());
            Assert.IsEmpty(a.DifferenceFrom(a));
            Assert.AreEqual(1f, PictureStats.LayoutMatch(a, a), 0.001f);
            var upsideDown = new PictureStats(Fill(64 * 36, i => i / 64 >= 18 ? land : sky), 64, 36);
            Assert.IsNotEmpty(upsideDown.DifferenceFrom(a));
        }
    }
}
