using OpenWorld.Rules.World;
using OpenWorld.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OpenWorld.Rendering
{
    /// <summary>
    /// The mirror on the water: near a river or the pool the world is drawn a second time as it is seen from below the surface, upside down, and Idukki/Water
    /// shows that picture where it mirrored only the sky before. Whether, how sharp and how strong is a rule (<see cref="Mirroring"/>).
    /// </summary>
    [RequireComponent(typeof(Camera)), DefaultExecutionOrder(510)]
    public sealed class WaterMirror : MonoBehaviour
    {
        const float LookEvery = 0.25f;
        const float UnderTheSurface = 0.06f; // cut a little below it, so that no gap shows along the bank

        static readonly int Picture = Shader.PropertyToID("_WaterMirror");
        static readonly int How = Shader.PropertyToID("_WaterMirrorHow");
        static readonly int TooFar = Shader.PropertyToID("_WaterTooFar");

        Camera _eye;
        UniversalAdditionalCameraData _asks;
        Camera _below;
        RenderTexture _picture;
        float _next;
        float _detail;
        float _grass;
        float _nearest = float.MaxValue;
        float _level;

        /// <summary>How much of the mirror is seen now, 0 to 1.</summary>
        public float Strength { get; private set; }

        void OnEnable()
        {
            _eye = GetComponent<Camera>();
            _asks = _eye.GetUniversalAdditionalCameraData();
            RenderPipelineManager.beginCameraRendering += DrawSimpler;
            RenderPipelineManager.endCameraRendering += DrawAsBefore;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= DrawSimpler;
            RenderPipelineManager.endCameraRendering -= DrawAsBefore;
            Show(0f);
            if (_below)
            {
                Destroy(_below.gameObject);
            }

            Release();
        }

        void LateUpdate()
        {
            if ((_next -= Time.unscaledDeltaTime) <= 0f)
            {
                _next = LookEvery;
                FindTheWater();
            }

            float sharp = QualityLevels.Instance ? QualityLevels.Instance.Now.Mirror : 0f;
            float strength = sharp > 0f ? Mirroring.Strength(_nearest, transform.position.y - _level) : 0f;
            Show(strength);
            if (strength <= 0f)
            {
                return;
            }

            Fit(sharp);
            LookFromBelow();
        }

        // Only for the look from below: no blades of grass, and trees and houses in simpler shapes. Nobody can tell in moving water, and it is the whole world
        // drawn a second time (the owner's phone by the river, 2027-01-01: 781,000 triangles).
        void DrawSimpler(ScriptableRenderContext context, Camera camera)
        {
            if (camera != _below)
            {
                return;
            }

            _detail = QualitySettings.lodBias;
            _grass = QualityLevels.Instance.Now.Grass;
            QualitySettings.lodBias = _detail * Mirroring.Detail;
            LetGrassReach(0f);
        }

        void DrawAsBefore(ScriptableRenderContext context, Camera camera)
        {
            if (camera != _below)
            {
                return;
            }

            QualitySettings.lodBias = _detail;
            LetGrassReach(_grass);
        }

        static void LetGrassReach(float metres)
        {
            foreach (Terrain ground in Ground.There()) // not those that hold the near trees: they have no grass to give back (P-0100)
            {
                ground.detailObjectDistance = metres;
            }
        }

        // The surface nearest to him sets the height of the mirror. Where the river has dropped further on, the shader lets the mirror go.
        void FindTheWater()
        {
            Vector3 me = transform.position;
            float best = float.MaxValue;
            float level = _level;
            bool through = !QualityLevels.Phone; // a computer has the picture behind the water always
            foreach (WaterMap map in WaterMap.All)
            {
                map.Around(me, Mirroring.Reach, (point, slope) =>
                {
                    float away = Mathf.Max(0f, new Vector2(point.x - me.x, point.z - me.z).magnitude - point.w);
                    through |= Mirroring.ShowsWhatLiesUnderIt(away, point.w);
                    if (point.w < Mirroring.Brook || away >= best)
                    {
                        return; // a brook is too narrow to mirror anything
                    }

                    best = away;
                    level = point.y;
                });
            }

            _nearest = best;
            _level = level;

            // The water shows what lies under it: it needs the picture behind it and how deep that is. A phone makes neither but here,
            // because both are carried out of the chip and back.
            CameraOverrideOption option = through ? CameraOverrideOption.On : CameraOverrideOption.UsePipelineSettings;
            Shader.SetGlobalFloat(TooFar, through ? 0f : 1f);
            _asks.requiresDepthOption = option;
            _asks.requiresColorOption = option;
        }

        void Show(float strength)
        {
            Strength = strength;
            Shader.SetGlobalVector(How, new Vector4(strength, _level, 0f, 0f));
            if (_below)
            {
                _below.enabled = strength > 0f;
            }
        }

        void Fit(float sharp)
        {
            int width = Mathf.Max(64, Mathf.RoundToInt(_eye.pixelWidth * sharp));
            int height = Mathf.Max(64, Mathf.RoundToInt(_eye.pixelHeight * sharp));
            if (_picture && _picture.width == width && _picture.height == height)
            {
                return;
            }

            Release();
            _picture = new RenderTexture(width, height, 24, RenderTextureFormat.DefaultHDR)
            {
                name = "Water mirror",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            Shader.SetGlobalTexture(Picture, _picture);
            if (!_below)
            {
                MakeTheEyeBelow();
            }

            _below.targetTexture = _picture;
        }

        void MakeTheEyeBelow()
        {
            var go = new GameObject("Eye under the water") { hideFlags = HideFlags.DontSave };
            _below = go.AddComponent<Camera>();
            _below.depth = _eye.depth - 10f;
            var settings = go.AddComponent<UniversalAdditionalCameraData>();
            settings.renderShadows = false;
            settings.renderPostProcessing = false;
            settings.requiresColorOption = CameraOverrideOption.Off;
            settings.requiresDepthOption = CameraOverrideOption.Off;
            settings.antialiasing = AntialiasingMode.None;
            settings.SetRenderer(1); // the light one, without ambient occlusion
        }

        // Mirrored in the surface, with its head up again: what it sees is the reflection upside down, and the shader reads it so.
        void LookFromBelow()
        {
            Transform eye = transform;
            Vector3 at = eye.position;
            _below.transform.position = new Vector3(at.x, 2f * _level - at.y, at.z);
            _below.transform.rotation = Quaternion.LookRotation(Mirrored(eye.forward), -Mirrored(eye.up));
            _below.fieldOfView = _eye.fieldOfView;
            _below.aspect = _eye.aspect;
            _below.nearClipPlane = _eye.nearClipPlane;
            _below.farClipPlane = QualityLevels.Instance.Now.MirrorSees;
            _below.clearFlags = _eye.clearFlags;
            _below.backgroundColor = _eye.backgroundColor;
            _below.cullingMask = _eye.cullingMask & ~(1 << LayerMask.NameToLayer("Water"));
            _below.ResetProjectionMatrix();
            if (!Mirroring.CutsAtTheSurface(at.y - _level))
            {
                return;
            }

            Vector3 surface = _below.worldToCameraMatrix.MultiplyPoint(new Vector3(at.x, _level - UnderTheSurface, at.z));
            Vector3 up = _below.worldToCameraMatrix.MultiplyVector(Vector3.up).normalized;
            _below.projectionMatrix = _below.CalculateObliqueMatrix(new Vector4(up.x, up.y, up.z, -Vector3.Dot(surface, up)));
        }

        static Vector3 Mirrored(Vector3 way)
        {
            return new Vector3(way.x, -way.y, way.z);
        }

        void Release()
        {
            if (!_picture)
            {
                return;
            }

            if (_below)
            {
                _below.targetTexture = null;
            }

            _picture.Release();
            Destroy(_picture);
            _picture = null;
        }
    }
}
