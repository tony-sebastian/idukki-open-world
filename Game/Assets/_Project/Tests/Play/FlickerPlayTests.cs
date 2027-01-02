using System.Collections;
using System.Linq;
using NUnit.Framework;
using OpenWorld.Rendering;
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
                _lastSeen = shot.GetPixels32();
                float[] three = _lastSeen.Select(c => c.r * 0.3f + c.g * 0.59f + c.b * 0.11f).ToArray();
                for (int i = 0; one != null && i < three.Length; i++)
                {
                    back[i] += (byte)(ThereAndBack(one[i], two[i], three[i]) ? 1 : 0);
                }

                one = two;
                two = three;
            }

            _flickMap = back.Select((times, i) => OnTheMap(times, _lastSeen[i])).ToArray();
            tell(back.Count(times => times >= 2) * 1000f / back.Length);
            Object.DestroyImmediate(shot);
        }

        static bool ThereAndBack(float one, float two, float three)
        {
            float a = two - one;
            float b = three - two;
            return a * b < 0f
                && Mathf.Min(Mathf.Abs(a), Mathf.Abs(b)) > 24f
                && Mathf.Abs(three - one) < 0.6f * Mathf.Max(Mathf.Abs(a), Mathf.Abs(b));
        }

        // Red where it flickers, yellowish where it jumped once, else grey as it was seen.
        static Color32 OnTheMap(int times, Color32 seen)
        {
            byte g = (byte)((seen.r + seen.g + seen.b) / 6);
            return times >= 2 ? new Color32(255, 40, 40, 255)
                : times == 1 ? new Color32((byte)Mathf.Min(255, g + 70), (byte)Mathf.Min(255, g + 60), g, 255)
                : new Color32(g, g, g, 255);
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

        /// <summary>How the picture is made at the moment, to be put back after a suspect was switched off.</summary>
        sealed class PictureSettings
        {
            readonly UniversalAdditionalCameraData _eye;
            readonly UniversalRenderPipelineAsset _urp = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            readonly float _bias = QualitySettings.lodBias;
            readonly AntialiasingMode _smoothing;
            readonly float _shadows;
            readonly float _scale;
            readonly int _renderer;

            public PictureSettings(Camera eye, int renderer)
            {
                _eye = eye.GetComponent<UniversalAdditionalCameraData>();
                _smoothing = _eye.antialiasing;
                _shadows = _urp.shadowDistance;
                _scale = _urp.renderScale;
                _renderer = renderer;
            }

            /// <summary>Without one of them: "no fading of levels", "nearest level only", "no shadows", "no occlusion", "no smoothing",
            /// "accumulated smoothing", "full size". Any other word: as it was.</summary>
            public void Without(string what)
            {
                QualitySettings.enableLODCrossFade = what != "no fading of levels";
                QualitySettings.lodBias = what == "nearest level only" ? 40f : _bias;
                _urp.shadowDistance = what == "no shadows" ? 0f : _shadows;
                _eye.SetRenderer(what == "no occlusion" ? 1 : _renderer);
                _eye.antialiasing =
                    what == "no smoothing" ? AntialiasingMode.None
                    : what == "accumulated smoothing" ? AntialiasingMode.TemporalAntiAliasing
                    : _smoothing;
                _urp.renderScale = what == "full size" ? 1f : _scale;
            }
        }

        readonly struct FlickPlace
        {
            public FlickPlace(string name, Vector3 at, Vector3 to, Vector3 step) =>
                (Name, At, Facing, Step) = (name, at, Quaternion.LookRotation(to - at), step);

            public string Name { get; }
            public Vector3 At { get; }
            public Quaternion Facing { get; }
            public Vector3 Step { get; }
        }

        /// <summary>The hunt: every place at two levels, then with one suspect after the other switched off, to see whose fault it is. Runs only when asked for
        /// by name; read the IDUKKI_FLICKER lines.</summary>
        [UnityTest, Explicit, Timeout(3000000)]
        public IEnumerator HuntForFlicker()
        {
            yield return Seconds(1f);
            Camera eye = AnEyeOfItsOwn();
            FlickPlace[] places = WhereToLook();
            float was = Time.timeScale;
            Debug.Log("IDUKKI_FLICKER thousandths of the picture: " + string.Join("  ", places.Select(p => p.Name)));
            foreach (int level in new[] { 1, 3 })
            {
                QualityLevels.Instance.Choose(level);
                Time.timeScale = 1f;
                yield return Seconds(1.5f);
                eye.nearClipPlane = 0.3f;
                var picture = new PictureSettings(eye, level == 3 ? 0 : 1);
                foreach (string without in new[] { "as it is", "no smoothing" })
                {
                    picture.Without(without);
                    Time.timeScale = 0f;
                    yield return Look(eye, places, $"level {level} {without, -22}", $"{level}_{without.Replace(' ', '_')}_", false);
                }

                // Standing still while the hour goes on as in the game: anything that changes there and back is the sun's shadow.
                Time.timeScale = 1f;
                picture.Without("nothing");
                Shader.SetGlobalFloat("_IdukkiWind", 0.0001f);
                yield return Look(eye, places, $"level {level} standing, time goes on  ", null, true);
            }

            Time.timeScale = was;
            RenderTexture target = eye.targetTexture;
            eye.targetTexture = null;
            target.Release();
            QualitySettings.enableLODCrossFade = true;
        }

        static IEnumerator Look(Camera eye, FlickPlace[] places, string told, string file, bool standing)
        {
            string shares = "";
            foreach (FlickPlace p in places)
            {
                float share = 0f;
                if (standing)
                {
                    OpenWorld.World.Daylight.Instance.Hold(9.6f);
                }

                yield return Creep(eye, eye.targetTexture, p.At, p.Facing, standing ? Vector3.zero : p.Step, x => share = x);
                shares += $"  {share, 6:0.00}";
                if (file != null)
                {
                    SaveFlick(file + p.Name);
                }
            }

            Debug.Log($"IDUKKI_FLICKER {told}{shares}");
        }

        // The game's camera with everything of ours on it switched off, drawing into a picture.
        static Camera AnEyeOfItsOwn()
        {
            Camera eye = Camera.main;
            foreach (MonoBehaviour m in eye.GetComponents<MonoBehaviour>())
            {
                if (m.GetType().Namespace != null && m.GetType().Namespace.StartsWith("Idukki", StringComparison.Ordinal))
                {
                    m.enabled = false;
                }
            }

            eye.targetTexture = new RenderTexture(FlickWide, FlickHigh, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            eye.cullingMask = ~0;
            eye.clearFlags = CameraClearFlags.Skybox;
            return eye;
        }

        FlickPlace[] WhereToLook()
        {
            Transform car = _vehicle.transform;
            Vector3 at = car.position;
            Vector3 up = Vector3.up;
            Vector3 shop = Idukki.World.Shop.All.OrderBy(s => (s.transform.position - at).sqrMagnitude).First().transform.position;
            var aside = new Vector3(0.012f, 0f, 0f);
            return new[]
            {
                new FlickPlace("road", at - car.forward * 6f + up * 2.4f, at + car.forward * 25f, new Vector3(0f, 0f, 0.02f)),
                new FlickPlace("roadside", at + car.right * -2f + up * 1.6f, at + car.right * -30f + up * 3f, aside),
                new FlickPlace("shops", Vector3.MoveTowards(shop, at, 14f) + up * 1.8f, shop + up * 1.5f, aside),
                new FlickPlace("hills", at + up * 26f, at + car.forward * 200f + up * 14f, new Vector3(0.05f, 0f, 0.05f)),
            };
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
