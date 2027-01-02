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
            Assert.IsTrue(QualitySettings.enableLODCrossFade, "fading is on in the quality settings");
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
                var jump = new float[3]; // one tree faded, the same not faded, one of the terrain's own
                yield return OneTreeByItself(mango.prefab, high, eye, jump);
                yield return OneTreeOfATerrain(mango, high, eye, jump);
                Debug.Log($"IDUKKI_SWAP outline near {_outlineNear}, far {_outlineFar}");
                Assert.That(_outlineFar.width / (float)_outlineNear.width, Is.InRange(0.8f, 1.25f), "far off it is as wide");
                Assert.That(_outlineFar.height / (float)_outlineNear.height, Is.InRange(0.9f, 1.1f), "and as high");
                Assert.Less(jump[0], jump[1] * 0.5f, $"one tree: {jump[0]:0.0000} faded, {jump[1]:0.0000} not");
                Assert.Less(jump[2], jump[1] * 0.6f, $"a tree of the terrain: {jump[2]:0.0000}, not faded {jump[1]:0.0000}");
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

        static IEnumerator OneTreeByItself(GameObject prefab, Vector3 at, Camera eye, float[] jump)
        {
            GameObject tree = Object.Instantiate(prefab, at, Quaternion.identity);
            LODGroup group = tree.GetComponent<LODGroup>();
            Assert.AreEqual(LODFadeMode.CrossFade, group.fadeMode);
            yield return null;
            jump[0] = Bias(eye, at + Vector3.up * 6f, "one tree, faded");
            group.fadeMode = LODFadeMode.None;
            yield return null;
            yield return null;
            jump[1] = Bias(eye, at + Vector3.up * 6f, "one tree, no fading");
            Object.Destroy(tree);
            yield return null;
        }

        static IEnumerator OneTreeOfATerrain(TreePrototype kind, Vector3 at, Camera eye, float[] jump)
        {
            var data = new TerrainData
            {
                heightmapResolution = 33,
                size = new Vector3(60f, 10f, 60f),
                treePrototypes = new[] { kind },
            };
            var tree = new TreeInstance
            {
                position = new Vector3(0.5f, 0f, 0.5f),
                widthScale = 1f,
                heightScale = 1f,
                color = Color.white,
                lightmapColor = Color.white,
            };
            data.SetTreeInstances(new[] { tree }, false);
            GameObject ground = Terrain.CreateTerrainGameObject(data);
            ground.transform.position = at - new Vector3(30f, 0f, 30f);
            ground.GetComponent<Terrain>().drawHeightmap = false;
            ground.GetComponent<Terrain>().treeDistance = 2000f;
            yield return null;
            yield return null;
            jump[2] = Bias(eye, at + Vector3.up * 6f, "a tree of the terrain");
            Object.Destroy(ground);
            Object.Destroy(data);
        }

        /// <summary>People have plainer bodies for further off, and further off they think and move less often without standing still.</summary>
        [UnityTest]
        public IEnumerator PeopleFarOffCostLittleAndStillWalk()
        {
            yield return OnFoot();
            foreach (var p in OpenWorld.People.Person.All)
            {
                SkinnedMeshRenderer body = p.GetComponentsInChildren<SkinnedMeshRenderer>()
                    .OrderByDescending(r => r.sharedMesh.vertexCount)
                    .First();
                Assert.Greater(body.sharedMesh.lodCount, 2, body.sharedMesh.name + " has plainer levels");
            }
            var walker = OpenWorld.People.Person.All.First(p => p.Walks);
            var me = _player.GetComponent<OpenWorld.Player.PlayerWalker>();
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

        const int Swap = 320; // points of the picture, each way
        static RectInt _outlineNear;
        static RectInt _outlineFar;

        // The largest change from one picture to the next, 0 to 1, while all levels pass by: the eye stands still and only the bias is let down in small steps,
        // so nothing else changes in the picture.
        static float Bias(Camera eye, Vector3 at, string what)
        {
            const int Steps = 90;
            const float Full = 3f;
            const float Least = 0.05f;
            var target = new RenderTexture(Swap, Swap, 24);
            var shot = new Texture2D(Swap, Swap, TextureFormat.RGB24, false);
            eye.targetTexture = target;
            eye.transform.position = at + new Vector3(0f, 1f, -30f);
            eye.transform.LookAt(at);
            eye.fieldOfView = 34f;
            var changes = new float[Steps + 1];
            Color32[] was = null;
            for (int i = 0; i <= Steps; i++)
            {
                QualitySettings.lodBias = Full * Mathf.Pow(Least / Full, i / (float)Steps);
                eye.Render();
                RenderTexture.active = target;
                shot.ReadPixels(new Rect(0, 0, Swap, Swap), 0, 0);
                shot.Apply();
                Color32[] now = shot.GetPixels32();
                changes[i] = was == null ? 0f : Change(was, now);
                was = now;
                _outlineNear = i == 0 ? Outline(now) : _outlineNear;
                _outlineFar = i == 72 ? Outline(now) : _outlineFar;
                if (i is 0 or 30 or 60)
                {
                    System.IO.Directory.CreateDirectory("Builds/Previews");
                    string name = what.Replace(' ', '_').Replace(",", "");
                    System.IO.File.WriteAllBytes($"Builds/Previews/swap_{name}_{i}.png", shot.EncodeToPNG());
                }
            }

            RenderTexture.active = null;
            eye.targetTexture = null;
            target.Release();
            Object.DestroyImmediate(shot);
            float worst = changes.Max();
            Debug.Log($"IDUKKI_SWAP {what}: largest step {worst:0.0000} at {System.Array.IndexOf(changes, worst)} of {Steps}");
            return worst;
        }

        static float Change(Color32[] was, Color32[] now)
        {
            long sum = 0;
            for (int k = 0; k < now.Length; k++)
            {
                sum += Mathf.Abs(now[k].g - was[k].g);
            }

            return sum / (255f * now.Length);
        }

        // Of what is not the colour of the sky in the corner.
        static RectInt Outline(Color32[] seen)
        {
            int l = Swap;
            int r = 0;
            int b = Swap;
            int t = 0;
            for (int i = 0; i < seen.Length; i++)
            {
                if (Mathf.Abs(seen[i].b - seen[0].b) + Mathf.Abs(seen[i].r - seen[0].r) >= 40)
                {
                    l = Mathf.Min(l, i % Swap);
                    r = Mathf.Max(r, i % Swap);
                    b = Mathf.Min(b, i / Swap);
                    t = Mathf.Max(t, i / Swap);
                }
            }

            return new RectInt(l, b, r - l, t - b);
        }
    }
}
