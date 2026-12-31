using System.IO;
using Idukki.People;
using NUnit.Framework;
using Unity.Collections;
using UnityEngine;

namespace Idukki.Tests
{
    /// <summary>The recording of the mundu being folded and let down (docs/ANIMATION.md), read as the game reads it.</summary>
    public sealed class ClothRecordingTests
    {
        const string File_ = "Assets/_Project/Art/Characters/Licensed/Animations/MunduMoves.bytes";

        static ClothRecording Open()
        {
            Assume.That(File.Exists(File_), "our own movements are kept locked; without the key there is nothing to read");
            return new ClothRecording(File.ReadAllBytes(File_));
        }

        static float Lowest(ClothRecording recording, bool up, bool shirt, float part)
        {
            using var cloth = new NativeArray<ClothRecording.Corner>(2 * recording.Columns * recording.Rows, Allocator.Temp);
            recording.Cloth(up, shirt, part, 1f, cloth);
            float lowest = float.MaxValue;
            foreach (ClothRecording.Corner corner in cloth)
            {
                Assert.AreEqual(1f, corner.Normal.magnitude, 0.01f, "every point knows which way it faces");
                lowest = Mathf.Min(lowest, corner.Place.y);
            }

            return lowest;
        }

        [Test]
        public void FoldingGoesFromTheAnkleToTheKneeAndLettingDownBack([Values] bool shirt)
        {
            ClothRecording recording = Open();
            Assert.Less(Lowest(recording, true, shirt, 0f), 0.10f, "it begins at the ankle");
            Assert.Greater(Lowest(recording, true, shirt, 1f), 0.45f, "and ends above the knee");
            Assert.Greater(Lowest(recording, false, shirt, 0f), 0.45f, "let down, it begins above the knee");
            Assert.Less(Lowest(recording, false, shirt, 1f), 0.10f, "and ends at the ankle");
        }

        [Test]
        public void FoldedOverAShirtItsFirstPartLiesInsideAndRoomIsLeftForTheShirt()
        {
            ClothRecording recording = Open();
            using var cloth = new NativeArray<ClothRecording.Corner>(2 * recording.Columns * recording.Rows, Allocator.Temp);
            recording.Cloth(true, true, 1f, 1f, cloth);
            // straight behind him, a hand's breadth under the waist: how far back the first part lies, and how far back what is folded over it
            float first = 0f;
            float lifted = float.MaxValue;
            for (int c = 0; c < recording.Columns; c++)
            {
                for (int r = 0; r < recording.Rows; r++)
                {
                    Vector3 at = cloth[c * recording.Rows + r].Place;
                    if (at.z > 0f || Mathf.Abs(at.x) > 0.03f || at.y < 0.88f || at.y > 0.92f)
                    {
                        continue;
                    }

                    float back = -at.z;
                    if (r < recording.Rows * 0.4f)
                    {
                        first = Mathf.Max(first, back);
                    }

                    if (r > recording.Rows * 0.6f)
                    {
                        lifted = Mathf.Min(lifted, back);
                    }
                }
            }

            Assert.Greater(first, 0f, "the first part is there");
            Assert.Greater(lifted - first, 0.005f, "the shirt's tail has its place between them");
        }

        /// <summary>How far down, from under his waist, cloth covers him in front without a gap, at the place across him where it covers least.</summary>
        static float CoveredDownTo(ClothRecording recording, NativeArray<ClothRecording.Corner> cloth)
        {
            const float top = 0.94f;
            const float step = 0.02f;
            float worst = 0f;
            for (float across = -0.12f; across <= 0.121f; across += step)
            {
                var filled = new bool[47]; // from the top down to the ground, two centimetres each
                for (int i = 0; i < recording.Columns * recording.Rows; i++)
                {
                    Vector3 at = cloth[i].Place;
                    int place = Mathf.FloorToInt((top - at.y) / step);
                    if (at.z > 0.02f && Mathf.Abs(at.x - across) < 0.012f && place >= 0 && place < filled.Length)
                    {
                        filled[place] = true;
                    }
                }

                int down = 0;
                while (down < filled.Length && (filled[down] || (down + 1 < filled.Length && filled[down + 1])))
                {
                    down++;
                }

                worst = Mathf.Max(worst, top - down * step);
            }

            return worst;
        }

        [Test]
        public void TheFrontStaysClosedAsHeKicksItUp([Values] bool up, [Values] bool shirt)
        {
            // The owner, 2026-12-31 02:07: near the top it is wrapped tight and does not move; his boxer, which ends at 0.73 m, is not seen.
            ClothRecording recording = Open();
            using var cloth = new NativeArray<ClothRecording.Corner>(2 * recording.Columns * recording.Rows, Allocator.Temp);
            for (int moment = 0; moment <= 40; moment++)
            {
                recording.Cloth(up, shirt, moment / 40f, 1f, cloth);
                Assert.Less(CoveredDownTo(recording, cloth), 0.735f, $"moment {moment} of 40");
            }
        }

        [Test]
        public void EveryBoneHasAProperTurnAtEveryMoment()
        {
            ClothRecording recording = Open();
            var turns = new Quaternion[recording.Bones.Length];
            for (int moment = 0; moment <= 20; moment++)
            {
                recording.Turns(true, true, moment / 20f, turns);
                foreach (Quaternion turn in turns)
                {
                    Assert.AreEqual(1f, Quaternion.Dot(turn, turn), 0.01f);
                }
            }
        }
    }
}
