using System.Collections;
using System.Linq;
using Idukki.People;
using Idukki.Player;
using Idukki.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Idukki.Tests.Play
{
    /// <summary>His clothes are cloth: what hangs free moves, what is held stays, and nothing flies off him.</summary>
    public sealed partial class DrivingPlayTests
    {
        [UnityTest, Timeout(300000)]
        public IEnumerator HisClothesMoveInTheWindAndStayOnHim()
        {
            yield return OnFoot();
            var wind = Object.FindAnyObjectByType<ClothInWind>();
            Assert.IsNotNull(wind, "the player's clothes are cloth");
            // Cloth is only worked out for what a camera sees, and these tests run with a camera that draws nothing. So the test asks for it by name.
            foreach (Cloth c in wind.Cloth)
            {
                if (c)
                {
                    c.GetComponent<SkinnedMeshRenderer>().updateWhenOffscreen = true;
                }
            }

            // folded up it is no cloth (P-0071), and another test may have left it so
            Object.FindAnyObjectByType<PlayerBody>().GetComponent<Mundu>().Wear(false);
            Weather.Instance.Set(Weather.Kind.Downpour, true, true);
            // Unseen he wears no cloth at all (P-0125), and the camera of these tests sees nothing: this once it sees him, and only him.
            Camera eye = Camera.main;
            int mask = eye.cullingMask;
            eye.cullingMask = 1 << wind.Cloth.First(c => c).gameObject.layer;
            yield return Seconds(2f);
            Cloth[] worn = wind.Cloth.Where(c => c && c.enabled && c.gameObject.activeInHierarchy).ToArray();
            Assert.GreaterOrEqual(worn.Length, 2, "his shirt and his mundu");
            foreach (Cloth cloth in worn)
            {
                yield return MovesAndStaysOn(cloth);
            }

            eye.cullingMask = mask;
            Weather.Instance.Set(Weather.Kind.Clear, true);
        }

        static IEnumerator MovesAndStaysOn(Cloth cloth)
        {
            ClothSkinningCoefficient[] limits = cloth.coefficients;
            int n = limits.Length;
            var low = new Vector3[n];
            var high = new Vector3[n];
            Vector3[] now = cloth.vertices;
            Assert.AreEqual(n, now.Length, cloth.name);
            for (int i = 0; i < n; i++)
            {
                low[i] = high[i] = now[i];
            }

            for (int k = 0; k < 30; k++)
            {
                yield return Seconds(0.1f);
                now = cloth.vertices;
                for (int i = 0; i < n; i++)
                {
                    Assert.IsFalse(float.IsNaN(now[i].x + now[i].y + now[i].z), cloth.name + ": a point of the cloth is nowhere");
                    low[i] = Vector3.Min(low[i], now[i]);
                    high[i] = Vector3.Max(high[i], now[i]);
                }
            }
            float free = 0f;
            float held = 0f;
            float far = 0f;
            int frees = 0;
            int helds = 0;
            for (int i = 0; i < n; i++)
            {
                float went = (high[i] - low[i]).magnitude;
                far = Mathf.Max(far, went);
                if (limits[i].maxDistance > 0.02f)
                {
                    free += went;
                    frees++;
                }
                else if (limits[i].maxDistance < 0.001f)
                {
                    held += went;
                    helds++;
                }
            }
            free /= Mathf.Max(1, frees);
            held /= Mathf.Max(1, helds);
            Debug.Log(
                $"IDUKKI_CLOTH_MOVES {cloth.name}: free points went {free * 1000f:0.0} mm on average, held points {held * 1000f:0.0} mm, "
                    + $"the farthest {far * 1000f:0} mm"
            );
            Assert.Less(far, 0.45f, cloth.name + ": cloth has flown off him");
            if (frees > 50)
            {
                Assert.Greater(free, held + 0.002f, cloth.name + ": what hangs free does not move more than what is held; it is rigid");
            }
        }
    }
}
