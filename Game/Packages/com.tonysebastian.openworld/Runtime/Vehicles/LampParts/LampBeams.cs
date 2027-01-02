using System.Collections.Generic;
using System.Linq;
using OpenWorld.Rules.Vehicles;
using UnityEngine;

namespace OpenWorld.Vehicles
{
    /// <summary>The light a vehicle throws on the road: one beam from the middle of its front, or one from each lamp (P-0116). How many, how far apart and how
    /// strong is the rule's (Rules/Vehicles/Lamps).</summary>
    sealed class LampBeams
    {
        const float FullBeam = 1500f;

        // A little higher than the glass: grazing light from lamp height hardly shows on tar.
        static readonly Vector3 OverTheGlass = new Vector3(0f, 0.35f, 0.35f);

        readonly Transform _vehicle;
        readonly Vector3 _middle;
        readonly float _strength;
        readonly float _apart;
        readonly List<Light> _beams = new List<Light>(2);

        /// <param name="middle">Between the lamps, on the vehicle.</param>
        public LampBeams(Transform vehicle, Headlamps.Glass[] glass, Vector3 middle, float strength)
        {
            _vehicle = vehicle;
            _middle = middle + OverTheGlass;
            _strength = strength;
            _apart = Lamps.Apart(glass.Where(g => g.Of && g.Front).Select(Reaches).DefaultIfEmpty(0f).Max());
        }

        public IReadOnlyList<Light> All => _beams;

        /// <param name="each">Each lamp throws its own; otherwise one light for both.</param>
        /// <param name="bright">0 to 1, by the dark.</param>
        public void Shine(bool each, float bright)
        {
            int wanted = Lamps.Beams(each ? _apart : 0f);
            while (_beams.Count < wanted)
            {
                _beams.Add(Make());
            }

            for (int i = 0; i < _beams.Count; i++)
            {
                float side = wanted == 1 ? 0f : i * 2 - 1;
                Light beam = _beams[i];
                beam.enabled = i < wanted;
                beam.intensity = FullBeam * _strength * Lamps.Share(wanted) * bright;
                beam.transform.SetLocalPositionAndRotation(
                    _middle + Vector3.right * (side * _apart),
                    Quaternion.Euler(Lamps.Down, side * Lamps.Out, 0f)
                );
            }
        }

        public void PutOut()
        {
            for (int i = 0; i < _beams.Count; i++)
            {
                if (_beams[i])
                {
                    _beams[i].enabled = false;
                }
            }
        }

        // How far to the side this piece of glass reaches from the middle of the vehicle.
        float Reaches(Headlamps.Glass glass)
        {
            Bounds b = glass.Of.GetComponent<MeshFilter>().sharedMesh.GetSubMesh(glass.Part).bounds;
            float Side(Vector3 at) => Mathf.Abs(_vehicle.InverseTransformPoint(glass.Of.transform.TransformPoint(at)).x);
            return Mathf.Max(Side(b.min), Side(b.max));
        }

        Light Make()
        {
            var go = new GameObject("Beam");
            go.transform.SetParent(_vehicle, false);
            var beam = go.AddComponent<Light>();
            beam.type = LightType.Spot;
            beam.range = 75f;
            beam.spotAngle = 56f;
            beam.innerSpotAngle = 8f;
            beam.color = new Color(1f, 0.93f, 0.80f);
            beam.shadows = LightShadows.None;
            beam.renderMode = LightRenderMode.ForcePixel;
            return beam;
        }
    }
}
