using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Idukki.Tests.Play
{
    /// <summary>The levels of detail: the swap from one to the next is not to be seen, neither on a tree standing by itself nor on one of the terrain's own,
    /// and people far off cost little.</summary>
    public sealed partial class DrivingPlayTests
    {
        [UnityTest, Timeout(600000)]
        public IEnumerator TheSwapBetweenLevelsOfDetailIsNotSeen()
        {
            yield return OnFoot();
            TreePrototype mango = Terrain
                .activeTerrains.SelectMany(t => t.terrainData.treePrototypes)
                .First(t => t.prefab.name == "PF_Tree_Mango_A");
            Vector3 high = _startPosition + Vector3.up * 400f;
            float bias = QualitySettings.lodBias;
            var eye = new GameObject("Eye").AddComponent<Camera>();
            eye.enabled = false;
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = new Color(0.6f, 0.7f, 0.8f);
            eye.farClipPlane = 600f;
            try
            {
                GameObject tree = Object.Instantiate(mango.prefab, high, Quaternion.identity);
                LODGroup group = tree.GetComponent<LODGroup>();
                Assert.AreEqual(LODFadeMode.CrossFade, group.fadeMode);
                yield return null;
                Vector3 middle = high + Vector3.up * 6f;
                float Walk(string what, bool fade)
                {
                    if (group)
                    {
                        group.fadeMode = fade ? LODFadeMode.CrossFade : LODFadeMode.None;
                    }

                    return Bias(eye, middle, what);
                }
                Assert.IsTrue(QualitySettings.enableLODCrossFade, "fading is on in the quality settings");
                float soft = Walk("one tree, faded", true);
                group.fadeMode = LODFadeMode.None;
                yield return null;
                yield return null;
                float hard = Walk("one tree, no fading", false);
                Object.Destroy(tree);
                yield return null;
                var data = new TerrainData
                {
                    heightmapResolution = 33,
                    size = new Vector3(60f, 10f, 60f),
                    treePrototypes = new[] { mango },
                };
                data.SetTreeInstances(
                    new[]
                    {
                        new TreeInstance
                        {
                            position = new Vector3(0.5f, 0f, 0.5f),
                            prototypeIndex = 0,
                            widthScale = 1f,
                            heightScale = 1f,
                            color = Color.white,
                            lightmapColor = Color.white,
                        },
                    },
                    false
                );
                GameObject ground = Terrain.CreateTerrainGameObject(data);
                ground.transform.position = high - new Vector3(30f, 0f, 30f);
                ground.GetComponent<Terrain>().drawHeightmap = false;
                ground.GetComponent<Terrain>().treeDistance = 2000f;
                yield return null;
                yield return null;
                float own = Bias(eye, middle, "a tree of the terrain");
                Debug.Log($"IDUKKI_SWAP outline near {_outlineNear}, far {_outlineFar}");
                Assert.That(_outlineFar.width / (float)_outlineNear.width, Is.InRange(0.8f, 1.25f), "far off it is as wide");
                Assert.That(_outlineFar.height / (float)_outlineNear.height, Is.InRange(0.9f, 1.1f), "and as high");
                Object.Destroy(ground);
                Object.Destroy(data);
                Assert.Less(soft, hard * 0.5f, $"one tree: {soft:0.0000} faded, {hard:0.0000} not");
                Assert.Less(own, hard * 0.6f, $"a tree of the terrain: {own:0.0000}, not faded {hard:0.0000}");
            }
            finally
            {
                QualitySettings.lodBias = bias;
                if (eye)
                {
                    Object.Destroy(eye.gameObject);
                }
            }
        }

        /// <summary>People have plainer bodies for further off, and further off they think and move less often without standing still.</summary>
        [UnityTest]
        public IEnumerator PeopleFarOffCostLittleAndStillWalk()
        {
            yield return OnFoot();
            foreach (var p in Idukki.People.Person.All)
            {
                SkinnedMeshRenderer body = p.GetComponentsInChildren<SkinnedMeshRenderer>()
                    .OrderByDescending(r => r.sharedMesh.vertexCount)
                    .First();
                Assert.Greater(body.sharedMesh.lodCount, 2, body.sharedMesh.name + " has plainer levels");
            }
            var walker = Idukki.People.Person.All.First(p => p.Walks);
            var me = _player.GetComponent<Idukki.Player.PlayerWalker>();
            Vector3 side = walker.transform.position + new Vector3(80f, 0f, 0f);
            if (Physics.Raycast(side + Vector3.up * 200f, Vector3.down, out RaycastHit hit, 500f))
            {
                side = hit.point;
            }

            me.Teleport(side + Vector3.up * 0.1f, 0f);
            yield return Seconds(1f);
            Assert.IsFalse(walker.GetComponent<Animator>().enabled, "moved by his own turn, not every frame");
            float gone = 0f;
            Vector3 was = walker.transform.position;
            for (int i = 0; i < 20 * FramesPerSecond && gone < 2f; i++)
            {
                yield return Frame();
                gone += Vector3.Distance(was, walker.transform.position);
                was = walker.transform.position;
            }
            Assert.Greater(gone, 1.5f, "he walks on");
            me.Teleport(walker.transform.position + walker.transform.right * 8f + Vector3.up * 0.5f, 0f);
            yield return Seconds(0.5f);
            Assert.IsTrue(walker.GetComponent<Animator>().enabled, "near by he moves every frame");
        }

        /// <summary>Not a test but a film, for the eye: grass and trees in the wind, 4 seconds in a breeze and 4 in a downpour, as pictures in
        /// Builds/Previews/wind. Runs only when it is asked for by name.</summary>
        [UnityTest, Explicit, Timeout(900000)]
        public IEnumerator FilmOfTheWind()
        {
            yield return OnFoot();
            System.IO.Directory.CreateDirectory("Builds/Previews/wind");
            var eye = new GameObject("Eye").AddComponent<Camera>();
            eye.enabled = false;
            eye.farClipPlane = 1500f;
            eye.fieldOfView = 48f;
            var target = new RenderTexture(854, 480, 24);
            eye.targetTexture = target;
            var shot = new Texture2D(854, 480, TextureFormat.RGB24, false);
            Vector3 stand = _startPosition + _startRotation * new Vector3(5.5f, 1.5f, 2f);
            Vector3 look = _startPosition + _startRotation * new Vector3(11f, 0.9f, 14f);
            if (Physics.Raycast(stand + Vector3.up * 30f, Vector3.down, out RaycastHit hit, 60f))
            {
                stand.y = hit.point.y + 1.5f;
            }

            eye.transform.position = stand;
            eye.transform.LookAt(look);
            foreach ((string name, float wind) in new[] { ("breeze", 1f), ("storm", 1.9f) })
            {
                for (int i = 0; i < 60; i++)
                {
                    for (int k = 0; k < Mathf.Max(1, FramesPerSecond / 15); k++)
                    {
                        yield return Frame();
                    }

                    Shader.SetGlobalFloat("_IdukkiWind", wind);
                    eye.Render();
                    RenderTexture.active = target;
                    shot.ReadPixels(new Rect(0, 0, 854, 480), 0, 0);
                    RenderTexture.active = null;
                    System.IO.File.WriteAllBytes($"Builds/Previews/wind/{name}_{i:00}.jpg", shot.EncodeToJPG(88));
                }
            }

            eye.targetTexture = null;
            Object.Destroy(eye.gameObject);
            target.Release();
            Object.Destroy(shot);
        }

        static RectInt _outlineNear;
        static RectInt _outlineFar;

        // The largest change from one picture to the next, 0 to 1, while all levels pass by: the eye stands still and only the bias is let down in small steps,
        // so nothing else changes in the picture.
        static float Bias(Camera eye, Vector3 at, string what)
        {
            var target = new RenderTexture(320, 320, 24);
            var shot = new Texture2D(320, 320, TextureFormat.RGB24, false);
            eye.targetTexture = target;
            eye.transform.position = at + new Vector3(0f, 1f, -30f);
            eye.transform.LookAt(at);
            eye.fieldOfView = 34f;
            Color32[] was = null;
            float worst = 0f;
            int where = 0;
            const int Steps = 90;
            float full = 3f;
            float least = 0.05f;
            for (int i = 0; i <= Steps; i++)
            {
                QualitySettings.lodBias = full * Mathf.Pow(least / full, i / (float)Steps);
                eye.Render();
                RenderTexture.active = target;
                shot.ReadPixels(new Rect(0, 0, 320, 320), 0, 0);
                shot.Apply();
                Color32[] now = shot.GetPixels32();
                if (was != null)
                {
                    long sum = 0;
                    for (int k = 0; k < now.Length; k++)
                    {
                        sum += Mathf.Abs(now[k].g - was[k].g);
                    }

                    float change = sum / (255f * now.Length);
                    if (change > worst)
                    {
                        worst = change;
                        where = i;
                    }
                }
                was = now;
                if (i is 0 or 72)
                {
                    int l = 320;
                    int r = 0;
                    int b = 320;
                    int t = 0;
                    for (int y = 0; y < 320; y++)
                    {
                        for (int x = 0; x < 320; x++)
                        {
                            Color32 c = now[y * 320 + x];
                            if (Mathf.Abs(c.b - now[0].b) + Mathf.Abs(c.r - now[0].r) < 40)
                            {
                                continue;
                            }

                            l = Mathf.Min(l, x);
                            r = Mathf.Max(r, x);
                            b = Mathf.Min(b, y);
                            t = Mathf.Max(t, y);
                        }
                    }

                    if (i == 0)
                    {
                        _outlineNear = new RectInt(l, b, r - l, t - b);
                    }
                    else
                    {
                        _outlineFar = new RectInt(l, b, r - l, t - b);
                    }
                }
                if (i is 0 or 30 or 60)
                {
                    System.IO.Directory.CreateDirectory("Builds/Previews");
                    System.IO.File.WriteAllBytes(
                        $"Builds/Previews/swap_{what.Replace(' ', '_').Replace(",", "")}_{i}.png",
                        shot.EncodeToPNG()
                    );
                }
            }
            RenderTexture.active = null;
            eye.targetTexture = null;
            target.Release();
            Object.DestroyImmediate(shot);
            Debug.Log($"IDUKKI_SWAP {what}: largest step {worst:0.0000} at {where} of {Steps}");
            return worst;
        }
    }
}
