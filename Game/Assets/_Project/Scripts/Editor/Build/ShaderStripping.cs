using System.Collections.Generic;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;

namespace Idukki.Editor.Build
{
    /// <summary>
    /// Leaves shaders out of a build that this game cannot reach, to save build time. Nothing visible changes.
    /// Everything else is stripped by settings (see SkyAndLighting.TuneRenderPipeline and Project Settings > Graphics);
    /// this class holds only the cases no setting covers, and each has a guard elsewhere that fails loudly if the case stops being true.
    /// </summary>
    public sealed class ShaderStripping : IPreprocessShaders
    {
        /// <summary>The terrain shader draws four ground layers per pass; the "Add Pass" shader exists only for a fifth layer onwards.</summary>
        public const int MaxTerrainLayers = 4;
        const string TerrainAddPass = "Hidden/Universal Render Pipeline/Terrain/Lit (Add Pass)";

        public int callbackOrder => 0;

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
        {
            if (shader.name == TerrainAddPass)
            {
                data.Clear(); // TerrainBuilder refuses a terrain with more than MaxTerrainLayers
            }
        }
    }
}
