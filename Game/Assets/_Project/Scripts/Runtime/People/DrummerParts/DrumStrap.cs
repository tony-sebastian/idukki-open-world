using UnityEngine;

namespace Idukki.People
{
    /// <summary>The band of cloth the drum hangs from: over the left shoulder, down the back and forward again under the right arm.</summary>
    sealed class DrumStrap
    {
        // From the neck, in his own directions, in metres; before the first and after the last it is tied to the drum's rim.
        static readonly Vector3[] OverHim =
        {
            new Vector3(-0.105f, -0.24f, 0.165f),
            new Vector3(-0.105f, -0.08f, 0.125f),
            new Vector3(-0.110f, 0.012f, 0.03f),
            new Vector3(-0.095f, -0.03f, -0.085f),
            new Vector3(0.02f, -0.18f, -0.135f),
            new Vector3(0.13f, -0.32f, -0.075f),
            new Vector3(0.165f, -0.38f, 0.05f),
        };

        readonly LineRenderer _band;
        readonly Transform _drum;
        readonly Transform _neck;
        readonly float _size;

        public DrumStrap(Transform him, Transform neck, Transform drum, Material cloth)
        {
            _neck = neck;
            _drum = drum;
            _size = him.localScale.y;
            var band = new GameObject("Strap");
            band.transform.SetParent(him, false);
            _band = band.AddComponent<LineRenderer>();
            _band.sharedMaterial = cloth;
            _band.useWorldSpace = true;
            _band.widthMultiplier = 0.034f * _size;
            _band.positionCount = OverHim.Length + 2;
            _band.numCornerVertices = 3;
            _band.textureMode = LineTextureMode.Tile;
        }

        public Renderer Band => _band;

        public void Lie(Quaternion turn)
        {
            Vector3 rim = _drum.position + _drum.up * 0.262f - _drum.forward * (0.07f * _size);
            Vector3 aside = _drum.right * (0.13f * _size);
            _band.SetPosition(0, rim - aside);
            for (int i = 0; i < OverHim.Length; i++)
            {
                _band.SetPosition(i + 1, _neck.position + turn * (OverHim[i] * _size));
            }

            _band.SetPosition(OverHim.Length + 1, rim + aside);
        }
    }
}
