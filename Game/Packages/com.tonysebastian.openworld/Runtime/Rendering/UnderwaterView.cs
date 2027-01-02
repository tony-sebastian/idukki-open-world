using OpenWorld.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace OpenWorld.Rendering
{
    /// <summary>
    /// The world as seen from under water. While the camera is at or below a surface, a sheet over the lens (Idukki/Underwater) dims and colours everything by
    /// how much water lies before it and lets the sun's shafts in; the surface overhead is drawn from below by its own shader; and sounds go dull.
    /// Also hands the water's patterns to all shaders, in the editor as well.
    /// </summary>
    [ExecuteAlways, RequireComponent(typeof(Camera)), DefaultExecutionOrder(500)]
    public sealed class UnderwaterView : MonoBehaviour
    {
        [SerializeField]
        Material _lens;

        [SerializeField]
        Texture2D _patterns;
        static readonly int Patterns = Shader.PropertyToID("_WaterPatterns");
        static readonly int Level = Shader.PropertyToID("_WaterLevel");
        static readonly int Deep = Shader.PropertyToID("_WaterDeep");
        Camera _camera;
        GameObject _sheet;
        AudioLowPassFilter _dull;
        float _deep;

        /// <summary>How far the camera is under the surface, in metres; 0 above it.</summary>
        public float Depth { get; private set; }
        public bool LensOn => _sheet && _sheet.activeSelf;

        public void Configure(Material lens, Texture2D patterns)
        {
            _lens = lens;
            _patterns = patterns;
            OnEnable();
        }

        /// <summary>For a second camera (pictures).</summary>
        public void CopyFrom(UnderwaterView other) => Configure(other._lens, other._patterns);

        void OnEnable()
        {
            _camera = GetComponent<Camera>();
            if (_patterns)
            {
                Shader.SetGlobalTexture(Patterns, _patterns);
            }
        }

        void OnDisable()
        {
            if (_sheet)
            {
                DestroyImmediate(_sheet);
            }

            if (_dull)
            {
                _dull.enabled = false;
            }
        }

        void LateUpdate()
        {
            if (Application.isPlaying)
            {
                Look(WaterMap.Find(transform.position, out Water here) ? here.Surface : float.NegativeInfinity);
            }
        }

        /// <summary>Sets the lens for where the camera is now. Called every frame in play, and by whoever takes pictures in the editor.</summary>
        public void Look(float surface)
        {
            Vector3 at = transform.position;
            if (!_camera)
            {
                OnEnable();
            }

            Depth = Mathf.Max(0f, surface - at.y);
            // The edge of the picture dips under before its middle does.
            bool on = at.y < surface + _camera.nearClipPlane * 1.3f + 0.05f;
            if (on && !_sheet)
            {
                MakeSheet();
            }

            if (_sheet && _sheet.activeSelf != on)
            {
                _sheet.SetActive(on);
            }

            if (on)
            {
                Shader.SetGlobalFloat(Level, surface);
                _deep = Mathf.Lerp(_deep, Depth, Application.isPlaying ? 1f - Mathf.Exp(-3f * Time.deltaTime) : 1f);
                Shader.SetGlobalFloat(Deep, _deep);
            }
            if (!Application.isPlaying)
            {
                return;
            }

            if (!_dull)
            {
                if (!on || !GetComponent<AudioListener>())
                {
                    return;
                }

                _dull = gameObject.AddComponent<AudioLowPassFilter>();
                _dull.cutoffFrequency = 22000f;
            }
            bool under = Depth > 0.02f;
            _dull.cutoffFrequency = Mathf.MoveTowards(
                _dull.cutoffFrequency,
                under ? Mathf.Lerp(900f, 420f, Depth / 6f) : 22000f,
                90000f * Time.unscaledDeltaTime
            );
            _dull.enabled = under || _dull.cutoffFrequency < 21000f;
        }

        void MakeSheet()
        {
            _sheet = new GameObject("Underwater Lens") { hideFlags = HideFlags.DontSave };
            _sheet.transform.SetParent(transform, false);
            _sheet.transform.localPosition = Vector3.forward;
            _sheet.layer = gameObject.layer;
            var mesh = new Mesh
            {
                name = "Lens",
                vertices = new[] { Vector3.zero, Vector3.right, Vector3.up },
                triangles = new[] { 0, 1, 2 },
                bounds = new Bounds(Vector3.zero, Vector3.one * 1000f),
            };
            _sheet.AddComponent<MeshFilter>().sharedMesh = mesh;
            var draw = _sheet.AddComponent<MeshRenderer>();
            draw.sharedMaterial = _lens;
            draw.shadowCastingMode = ShadowCastingMode.Off;
            draw.receiveShadows = false;
            draw.lightProbeUsage = LightProbeUsage.Off;
        }
    }
}
