using System.Collections.Generic;
using OpenWorld.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Idukki.DevTools
{
    /// <summary>
    /// The eye high over him. It looks straight down, north up. Most of the time what is drawn for it is decided by the eye he plays with (its culling
    /// matrix): what that one leaves out is missing here too. Now and then it draws everything there is, and the two are put together in one picture
    /// (shader Hidden/Idukki/TopView): what is not drawn is grey, what is drawn where he does not look is red.
    /// </summary>
    sealed class TopEye
    {
        const int Points = 512;
        const float High = 900f;
        const float Deep = 2200f;
        const float FineAcross = 70f; // from so far above, a tree would be a flat picture seen from its edge

        const float Wider = 1.3f; // the picture of everything is older: he may have gone on meanwhile

        static readonly Color Nothing = new Color(1f, 0f, 1f, 1f);

        readonly RenderTexture _drawn = Sheet("Drawn, from above", 24);
        readonly RenderTexture _all = Sheet("All, from above", 24);
        readonly Material _mixed = new Material(Resources.Load<Shader>("TopView")) { hideFlags = HideFlags.DontSave };
        readonly Camera _eye;
        readonly GameObject _go;
        Camera _his;
        Vector3 _at;
        Vector3 _allAt;
        float _across = 1f;
        float _allAcross = 1f;
        float _detail;
        bool _everything;
        bool _fog;

        /// <summary>The finished picture.</summary>
        public RenderTexture Picture { get; } = Sheet("View from above", 0);

        /// <summary>What his eye has drawn, on magenta.</summary>
        public RenderTexture Drawn => _drawn;

        public TopEye()
        {
            _go = new GameObject("Eye high over him") { hideFlags = HideFlags.DontSave };
            _eye = _go.AddComponent<Camera>();
            _eye.orthographic = true;
            _eye.nearClipPlane = 1f;
            _eye.farClipPlane = Deep;
            _eye.clearFlags = CameraClearFlags.SolidColor;
            _eye.backgroundColor = Nothing;
            _eye.enabled = false;
            var settings = _go.AddComponent<UniversalAdditionalCameraData>();
            settings.renderShadows = false;
            settings.renderPostProcessing = false;
            settings.requiresColorOption = CameraOverrideOption.Off;
            settings.requiresDepthOption = CameraOverrideOption.Off;
            settings.antialiasing = AntialiasingMode.None;
            settings.SetRenderer(1); // the light one, without ambient occlusion
            RenderPipelineManager.beginContextRendering += Before;
            RenderPipelineManager.beginCameraRendering += ItsTurn;
            RenderPipelineManager.endCameraRendering += After;
        }

        /// <summary>Draws a new picture with this one of the game's.</summary>
        /// <param name="his">The eye he plays with.</param>
        /// <param name="across">Metres from one side of the picture to the other.</param>
        /// <param name="everything">All there is, not only what he sees.</param>
        public void Draw(Camera his, float across, bool everything)
        {
            _his = his;
            _everything = everything;
            Vector3 at = his.transform.position;
            if (everything)
            {
                across *= Wider;
                _allAt = at;
                _allAcross = across;
            }
            else
            {
                _at = at;
                _across = across;
            }

            _eye.targetTexture = everything ? _all : _drawn;
            _eye.transform.SetPositionAndRotation(at + Vector3.up * High, Quaternion.Euler(90f, 0f, 0f));
            _eye.orthographicSize = across * 0.5f;
            _eye.cullingMask = his.cullingMask;
            _eye.depth = his.depth - 5f;
            _eye.enabled = true;
        }

        /// <summary>No new picture with this one; the last stays.</summary>
        public void Rest() => _eye.enabled = false;

        /// <summary>Puts the last two pictures together.</summary>
        /// <param name="ahead">Which way he looks over the ground, north up.</param>
        /// <param name="half">The cosine of half the angle he sees.</param>
        public void Mix(Vector2 ahead, float half)
        {
            float scale = _across / _allAcross;
            Vector3 gone = (_at - _allAt) / _allAcross;
            _mixed.SetTexture("_Drawn", _drawn);
            _mixed.SetTexture("_All", _all);
            _mixed.SetVector("_AllAt", new Vector4(scale, 0.5f - 0.5f * scale + gone.x, 0.5f - 0.5f * scale + gone.z));
            _mixed.SetVector("_Sight", new Vector4(ahead.x, ahead.y, half));
            Graphics.Blit(null, Picture, _mixed);
        }

        public void Destroy()
        {
            RenderPipelineManager.beginContextRendering -= Before;
            RenderPipelineManager.beginCameraRendering -= ItsTurn;
            RenderPipelineManager.endCameraRendering -= After;
            _eye.targetTexture = null;
            Object.Destroy(_go);
            foreach (RenderTexture sheet in new[] { _drawn, _all, Picture })
            {
                sheet.Release();
                Object.Destroy(sheet);
            }

            Object.Destroy(_mixed);
        }

        static RenderTexture Sheet(string name, int depth) =>
            // A Mac reads no picture back whose colours lie the other way round, as its own do.
            new RenderTexture(Points, Points, depth, UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_SRGB)
            {
                name = name,
                hideFlags = HideFlags.DontSave,
            };

        // He has looked about since it was asked for: what counts is his view as it is drawn. Before any eye's turn: trees and stones are chosen by it.
        void Before(ScriptableRenderContext context, List<Camera> eyes)
        {
            if (!_his || !eyes.Contains(_eye))
            {
                return;
            }

            if (_everything)
            {
                _eye.ResetCullingMatrix();
            }
            else
            {
                _eye.cullingMatrix = _his.projectionMatrix * _his.worldToCameraMatrix;
            }
        }

        // What is changed for everybody is changed only while this eye draws: the mirror on the water is drawn before it with the same picture, and had no
        // ground in it (P-0136).
        void ItsTurn(ScriptableRenderContext context, Camera camera)
        {
            if (camera != _eye || !_his)
            {
                return;
            }

            _detail = QualitySettings.lodBias;
            _fog = RenderSettings.fog;
            QualitySettings.lodBias = _detail * Mathf.Max(1f, _eye.orthographicSize * 2f / FineAcross);
            RenderSettings.fog = false;
            LetGroundBeDrawn(_everything); // another eye's view does not decide about the ground: all of it would be there
        }

        void After(ScriptableRenderContext context, Camera camera)
        {
            if (camera != _eye || !_his)
            {
                return;
            }

            QualitySettings.lodBias = _detail;
            RenderSettings.fog = _fog;
            LetGroundBeDrawn(true);
        }

        static void LetGroundBeDrawn(bool drawn)
        {
            foreach (Terrain ground in Ground.There())
            {
                ground.drawHeightmap = drawn;
            }
        }
    }
}
