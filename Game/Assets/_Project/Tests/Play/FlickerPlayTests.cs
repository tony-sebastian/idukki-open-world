using System.Collections;
using System.Linq;
using Idukki.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using StringComparison = System.StringComparison;

namespace Idukki.Tests.Play
{
    /// <summary>
    /// Flicker found by measuring. The world stands still and the camera creeps along, a centimetre or two a picture. What belongs to the scene then changes
    /// slowly in one direction; a point that jumps there and back is flicker: two surfaces in
    /// one place, a shadow that cannot decide, leaves thinner than a point of the picture, the dots of a fade. Each place gives a share of the picture that
    /// flickers, and a map of where (Builds/Previews/flicker_*.png).
    /// </summary>
    public sealed partial class DrivingPlayTests
    {
        const int FlickWide = 800;
        const int FlickHigh = 450;
        const int FlickFrames = 10;
        static Color32[] _lastSeen;
        static Color32[] _flickMap;

        // The share of points, in thousandths, that jump there and back by more than a tenth of the brightness at least twice in the run.
        static IEnumerator Creep(Camera eye, RenderTexture target, Vector3 from, Quaternion facing, Vector3 step, System.Action<float> tell)
        {
            var shot = new Texture2D(FlickWide, FlickHigh, TextureFormat.RGB24, false);
            var back = new byte[FlickWide * FlickHigh];
            float[] one = null;
            float[] two = null;
            for (int f = 0; f < FlickFrames + 2; f++)
            {
                eye.transform.SetPositionAndRotation(from + facing * step * f, facing);
                yield return null;
                if (f < 2)
                {
                    continue;
                }

                RenderTexture.active = target;
                shot.ReadPixels(new Rect(0, 0, FlickWide, FlickHigh), 0, 0);
                RenderTexture.active = null;
                Color32[] now = shot.GetPixels32();
                var three = new float[now.Length];
                for (int i = 0; i < now.Length; i++)
                {
                    three[i] = now[i].r * 0.3f + now[i].g * 0.59f + now[i].b * 0.11f;
                    if (one == null)
                    {
                        continue;
                    }

                    float a = two[i] - one[i];
                    float b = three[i] - two[i];
                    if (
                        a * b < 0f
                        && Mathf.Min(Mathf.Abs(a), Mathf.Abs(b)) > 24f
                        && Mathf.Abs(three[i] - one[i]) < 0.6f * Mathf.Max(Mathf.Abs(a), Mathf.Abs(b))
                    )
                    {
                        back[i]++;
                    }
                }
                one = two;
                two = three;
                _lastSeen = now;
            }
            int bad = 0;
            _flickMap = new Color32[back.Length];
            for (int i = 0; i < back.Length; i++)
            {
                if (back[i] >= 2)
                {
                    bad++;
                }

                Color32 c = _lastSeen[i];
                byte g = (byte)((c.r + c.g + c.b) / 6);
                _flickMap[i] =
                    back[i] >= 2 ? new Color32(255, 40, 40, 255)
                    : back[i] == 1 ? new Color32((byte)Mathf.Min(255, g + 70), (byte)Mathf.Min(255, g + 60), g, 255)
                    : new Color32(g, g, g, 255);
            }
            tell(bad * 1000f / back.Length);
            Object.DestroyImmediate(shot);
        }

        static void SaveFlick(string name)
        {
            var t = new Texture2D(FlickWide, FlickHigh * 2, TextureFormat.RGB24, false);
            t.SetPixels32(0, FlickHigh, FlickWide, FlickHigh, _lastSeen);
            t.SetPixels32(0, 0, FlickWide, FlickHigh, _flickMap);
            System.IO.Directory.CreateDirectory("Builds/Previews");
            System.IO.File.WriteAllBytes($"Builds/Previews/flicker_{name}.png", t.EncodeToPNG());
            Object.DestroyImmediate(t);
        }

        /// <summary>The hunt: every place at two levels, then with one suspect after the other switched off, to see whose fault it is. Runs only when asked for
        /// by name; read the IDUKKI_FLICKER lines.</summary>
        [UnityTest, Explicit, Timeout(3000000)]
        public IEnumerator HuntForFlicker()
        {
            yield return Seconds(1f);
            Camera eye = Camera.main;
            var data = eye.GetComponent<UniversalAdditionalCameraData>();
            foreach (MonoBehaviour m in eye.GetComponents<MonoBehaviour>())
            {
                if (m.GetType().Namespace != null && m.GetType().Namespace.StartsWith("Idukki", StringComparison.Ordinal))
                {
                    m.enabled = false;
                }
            }

            var target = new RenderTexture(FlickWide, FlickHigh, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            eye.targetTexture = target;
            eye.cullingMask = ~0;
            eye.clearFlags = CameraClearFlags.Skybox;
            eye.nearClipPlane = 0.3f;
            var urp = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            Transform car = _vehicle.transform;
            Vector3 shop = Idukki
                .World.Shop.All.OrderBy(s => (s.transform.position - car.position).sqrMagnitude)
                .First()
                .transform.position;
            var places = new (string name, Vector3 at, Vector3 to, Vector3 step)[]
            {
                ("road", car.position - car.forward * 6f + Vector3.up * 2.4f, car.position + car.forward * 25f, new Vector3(0f, 0f, 0.02f)),
                (
                    "roadside",
                    car.position + car.right * -2f + Vector3.up * 1.6f,
                    car.position + car.right * -30f + Vector3.up * 3f,
                    new Vector3(0.012f, 0f, 0f)
                ),
                (
                    "shops",
                    Vector3.MoveTowards(shop, car.position, 14f) + Vector3.up * 1.8f,
                    shop + Vector3.up * 1.5f,
                    new Vector3(0.012f, 0f, 0f)
                ),
                (
                    "hills",
                    car.position + Vector3.up * 26f,
                    car.position + car.forward * 200f + Vector3.up * 14f,
                    new Vector3(0.05f, 0f, 0.05f)
                ),
            };
            float was = Time.timeScale;
            float bias = 0f;
            string Say(System.Collections.Generic.List<float> v) => string.Join("  ", v.Select(x => $"{x, 6:0.00}"));
            Debug.Log("IDUKKI_FLICKER thousandths of the picture: " + string.Join("  ", places.Select(p => p.name)));
            foreach (int level in new[] { 1, 3 })
            {
                QualityLevels.Instance.Choose(level);
                bias = QualitySettings.lodBias;
                Time.timeScale = 1f;
                yield return Seconds(1.5f);
                eye.nearClipPlane = 0.3f;
                int renderer = level == 3 ? 0 : 1;
                AntialiasingMode aa = data.antialiasing;
                float shadows = urp.shadowDistance;
                float scale = urp.renderScale;
                foreach (string without in new[] { "as it is", "no smoothing" })
                {
                    QualitySettings.enableLODCrossFade = without != "no fading of levels";
                    QualitySettings.lodBias = without == "nearest level only" ? 40f : bias;
                    urp.shadowDistance = without == "no shadows" ? 0f : shadows;
                    data.SetRenderer(without == "no occlusion" ? 1 : renderer);
                    data.antialiasing =
                        without == "no smoothing" ? AntialiasingMode.None
                        : without == "accumulated smoothing" ? AntialiasingMode.TemporalAntiAliasing
                        : aa;
                    urp.renderScale = without == "full size" ? 1f : scale;
                    Time.timeScale = 0f;
                    var found = new System.Collections.Generic.List<float>();
                    foreach (var p in places)
                    {
                        float share = 0f;
                        yield return Creep(eye, target, p.at, Quaternion.LookRotation(p.to - p.at), p.step, x => share = x);
                        found.Add(share);
                        if (without is "as it is" or "accumulated smoothing" or "no fading of levels")
                        {
                            SaveFlick($"{level}_{without.Replace(' ', '_')}_{p.name}");
                        }
                    }
                    Debug.Log($"IDUKKI_FLICKER level {level} {without, -22} {Say(found)}");
                }
                // Standing still while the hour goes on as in the game: anything that changes there and back is the sun's shadow.
                Time.timeScale = 1f;
                QualitySettings.enableLODCrossFade = true;
                QualitySettings.lodBias = bias;
                urp.shadowDistance = shadows;
                data.SetRenderer(renderer);
                data.antialiasing = aa;
                urp.renderScale = scale;
                Shader.SetGlobalFloat("_IdukkiWind", 0.0001f);
                {
                    var found = new System.Collections.Generic.List<float>();
                    foreach (var p in places)
                    {
                        float share = 0f;
                        Idukki.World.Daylight.Instance.Hold(9.6f);
                        yield return Creep(eye, target, p.at, Quaternion.LookRotation(p.to - p.at), Vector3.zero, x => share = x);
                        found.Add(share);
                    }
                    Debug.Log($"IDUKKI_FLICKER level {level} standing, time goes on   {Say(found)}");
                }
            }
            Time.timeScale = was;
            eye.targetTexture = null;
            target.Release();
            QualitySettings.enableLODCrossFade = true;
        }

        /// <summary>A film of a drive as the player sees it from behind, for the eye: no trails behind what moves, nothing that twinkles.
        /// Builds/Previews/drive/*.jpg, 15 a second. Only when asked for by name.</summary>
        [UnityTest, Explicit, Timeout(1800000)]
        public IEnumerator FilmOfADrive()
        {
            QualityLevels.Instance.Choose(3);
            yield return Seconds(1f);
            System.IO.Directory.CreateDirectory("Builds/Previews/drive");
            Camera eye = Camera.main;
            var target = new RenderTexture(FlickWide, FlickHigh, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var shot = new Texture2D(FlickWide, FlickHigh, TextureFormat.RGB24, false);
            _player.GetInto(_vehicle);
            _vehicle.Teleport(_startPosition + Vector3.up * 0.2f, _startRotation);
            yield return Seconds(1f);
            Hold(Key.W);
            yield return Seconds(3f);
            int mask = eye.cullingMask;
            eye.targetTexture = target;
            eye.cullingMask = ~0;
            eye.clearFlags = CameraClearFlags.Skybox;
            for (int i = 0; i < 40; i++)
            {
                yield return Frame();
                RenderTexture.active = target;
                shot.ReadPixels(new Rect(0, 0, FlickWide, FlickHigh), 0, 0);
                RenderTexture.active = null;
                System.IO.File.WriteAllBytes($"Builds/Previews/drive/{i:00}.jpg", shot.EncodeToJPG(92));
            }
            Hold();
            eye.targetTexture = null;
            eye.cullingMask = mask;
            target.Release();
            Object.Destroy(shot);
            QualityLevels.Instance.Choose(2);
        }
    }
}
