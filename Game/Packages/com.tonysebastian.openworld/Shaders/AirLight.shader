// Light in the air: where the sun comes between leaves and roofs, the haze it passes through is lit and the haze in shadow is not. A ray from the eye through each point of a small picture (a quarter of the screen each way) asks
// the sun's own shadows at a few places, a little differently in each picture; the small picture is laid over the large one without crossing the edges of things. Rendering/AirLight says when and how strongly.
Shader "OpenWorld/AirLight"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" } ZWrite Off ZTest Always Cull Off
        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        float4 _AirLight;          // how strong, how far (metres), how many steps, a number that changes with each picture
        ENDHLSL
        Pass
        {
            Name "March"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            float2 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float depth = SampleSceneDepth(i.texcoord); float3 there = ComputeWorldSpacePosition(i.texcoord, depth, UNITY_MATRIX_I_VP), eye = GetCameraPositionWS(), way = there - eye;
                float far_ = length(way); way /= far_; float gone = min(far_, _AirLight.y); int steps = (int)_AirLight.z; float each = gone / steps, at = each * frac(InterleavedGradientNoise(i.positionCS.xy, 0) + _AirLight.w); float lit = 0;
                UNITY_LOOP for (int k = 0; k < steps; k++) { float4 coord = TransformWorldToShadowCoord(eye + way * at); lit += MainLightRealtimeShadow(coord); at += each; }
                // Haze throws light on forwards: it is brightest towards the sun.
                float towards = dot(way, _MainLightPosition.xyz), g = 0.72, phase = (1 - g * g) / pow(max(1 + g * g - 2 * g * towards, 1e-3), 1.5) * 0.25;
            #if UNITY_REVERSED_Z
                bool sky = depth <= 0;
            #else
                bool sky = depth >= 1;
            #endif
                return float2(lit / steps * gone / _AirLight.y * (phase * 0.85 + 0.12) * (sky ? 0.3 : 1), LinearEyeDepth(depth, _ZBufferParams));          // the photographed sky has its own haze
            }
            ENDHLSL
        }
        Pass
        {
            Name "Lay over" Blend One One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float here = LinearEyeDepth(SampleSceneDepth(i.texcoord), _ZBufferParams); float sum = 0, weights = 1e-4;
                // Nine points of the small picture round this one; those of another distance count little.
                for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { float2 s = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, i.texcoord + float2(x, y) * _BlitTexture_TexelSize.xy, 0).rg; float w = 1 / (0.05 + abs(s.g - here) / here); sum += s.r * w; weights += w; }
                return half4(_MainLightColor.rgb * (sum / weights * _AirLight.x), 0);
            }
            ENDHLSL
        }
    }
}
