using Idukki.Cameras;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Idukki.Vehicles
{
    /// <summary>
    /// A mirror that shows what is behind: a small picture drawn by an eye of its own that stands where the driver's is behind the glass. Only while the player
    /// sits at this wheel and looks out
    /// from the driver's seat, one mirror a frame in turn, and not on the lowest graphics levels, where the glass stays grey.
    /// </summary>
    public sealed partial class Mirror : MonoBehaviour
    {
        const int Tall = 144;

        [AutoStaticsCleanup]
        static int _count;

        [SerializeField]
        MeshRenderer _glass;

        [SerializeField]
        float _across = 0.2f;

        [SerializeField]
        float _high = 0.06f;
        int _mine;
        Camera _eye;
        RenderTexture _picture;
        MaterialPropertyBlock _look;
        VehicleController _vehicle;
        VehicleCabin _cabin;
        FollowCamera _view;

        public void Configure(MeshRenderer glass, float across, float high)
        {
            _glass = glass;
            _across = across;
            _high = high;
        }

        /// <summary>Whether it shows a picture now. For tests.</summary>
        public bool Shows { get; private set; }

        void Awake()
        {
            _vehicle = GetComponentInParent<VehicleController>();
            _cabin = _vehicle.GetComponent<VehicleCabin>();
            _mine = _count++;
        }

        void OnDestroy()
        {
            if (_picture)
            {
                _picture.Release();
            }

            if (_eye)
            {
                Destroy(_eye.gameObject);
            }
        }

        void LateUpdate()
        {
            Camera main = Camera.main;
            if (!_view && main)
            {
                _view = main.GetComponent<FollowCamera>();
            }

            var levels = Rendering.QualityLevels.Instance;
            Player.PlayerSession player = Player.PlayerSession.Instance;
            bool on =
                main
                && player
                && player.Vehicle == _vehicle
                && _view
                && _view.enabled
                && _view.CurrentView == FollowCamera.View.Driver
                && (!levels || levels.Current >= Rendering.QualityLevels.Level.Medium);
            if (on != Shows)
            {
                Shows = on;
                if (!on && _glass)
                {
                    _glass.SetPropertyBlock(null);
                }
            }
            if (!on || Time.frameCount % 3 != _mine % 3)
            {
                return;
            }

            if (!_eye)
            {
                _picture = new RenderTexture(Mathf.RoundToInt(Tall * _across / _high), Tall, 16) { name = "Mirror" };
                _eye = new GameObject("Mirror Eye").AddComponent<Camera>();
                _eye.enabled = false;
                _eye.farClipPlane = 260f;
                _eye.targetTexture = _picture;
                _eye.allowHDR = false;
                _eye.allowMSAA = false;
                _eye.cullingMask = main.cullingMask;
                _look = new MaterialPropertyBlock();
                _look.SetTexture("_BaseMap", _picture);
                _look.SetColor("_BaseColor", Color.white);
                _look.SetVector("_BaseMap_ST", new Vector4(-1f, 1f, 1f, 0f));
            }
            // The driver's eye mirrored in the glass looks out through it; what is nearer than the glass is left out.
            Vector3 eye = _vehicle.transform.TransformPoint(_cabin.DriverEye),
                at = transform.position,
                n = -transform.forward,
                seen = eye - 2f * Vector3.Dot(eye - at, n) * n,
                way = at - seen;
            float far = way.magnitude;
            _eye.transform.SetPositionAndRotation(seen, Quaternion.LookRotation(way, transform.up));
            _eye.nearClipPlane = far + 0.35f;
            _eye.fieldOfView = 2f * Mathf.Atan(_high * 0.5f / far) * Mathf.Rad2Deg * 1.35f;
            _eye.aspect = _across / _high;
            _eye.Render();
            _glass.SetPropertyBlock(_look);
        }
    }
}
