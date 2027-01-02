using UnityEngine;
using UnityEngine.Rendering;

namespace OpenWorld.World
{
    /// <summary>
    /// Owns the scene's sky light: a three-colour gradient (zenith, horizon, ground bounce) chosen by the world importer from the sky photograph.
    /// The colours are also saved in the scene's lighting settings; this component re-applies them on load because Unity only rebuilds its
    /// ambient probe when a value actually changes, and a scene that was never baked otherwise starts with a black one.
    /// </summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class EnvironmentLighting : MonoBehaviour
    {
        [SerializeField, ColorUsage(false, true)]
        Color _sky = Color.white;

        [SerializeField, ColorUsage(false, true)]
        Color _horizon = Color.gray;

        [SerializeField, ColorUsage(false, true)]
        Color _ground = Color.black;

        public void Configure(Color sky, Color horizon, Color ground)
        {
            _sky = sky;
            _horizon = horizon;
            _ground = ground;
            Apply();
        }

        void OnEnable() => Apply();

        public void Apply()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.black; // force a change so the probe is rebuilt even when the stored values already match
            RenderSettings.ambientSkyColor = _sky;
            RenderSettings.ambientEquatorColor = _horizon;
            RenderSettings.ambientGroundColor = _ground;
        }
    }
}
