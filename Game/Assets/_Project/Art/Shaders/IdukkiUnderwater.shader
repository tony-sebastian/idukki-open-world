// Drawn over the whole picture while the camera is at or below a water surface. For every pixel: how far the line of sight runs through water (to what it hits or to the
// surface overhead), what light is left over that way, and what the water itself gives off. The part of the picture that is above the waterline is left alone, so a
// camera half under shows both. Pass 1 dims, pass 2 adds.
Shader "Idukki/Underwater"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+400" "RenderPipeline" = "UniversalPipeline" }
        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "IdukkiWater.hlsl"
        float _WaterLevel, _WaterDeep;
        struct Varyings { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };
        Varyings Vert(uint id : SV_VertexID) { Varyings o; o.uv = float2((id << 1) & 2, id & 2); o.clip = float4(o.uv * 2 - 1, UNITY_NEAR_CLIP_VALUE, 1); if (_ProjectionParams.x < 0) o.uv.y = 1 - o.uv.y; return o; }

        // Metres of water along the line of sight; the way it looks; where it ends.
        float Through(float2 uv, out float3 way, out float3 ends, out float3 lens)
        {
            float raw = SampleSceneDepth(uv);
            #if !UNITY_REVERSED_Z
            raw = lerp(UNITY_NEAR_CLIP_VALUE, 1, raw); float nearRaw = UNITY_NEAR_CLIP_VALUE;
            #else
            float nearRaw = 1;
            #endif
            ends = ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP); lens = ComputeWorldSpacePosition(uv, nearRaw, UNITY_MATRIX_I_VP); float3 to = ends - _WorldSpaceCameraPos; float reach = length(to); way = to / max(reach, 1e-4);
            if (way.y > 1e-4) reach = min(reach, max(0, (_WaterLevel - _WorldSpaceCameraPos.y) / way.y)); ends = _WorldSpaceCameraPos + way * reach; return reach;
        }
        ENDHLSL
        Pass
        {
            Name "Dim" Tags { "LightMode" = "SRPDefaultUnlit" } Cull Off ZWrite Off ZTest Always Blend Zero SrcColor
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings i) : SV_Target
            {
                float3 way, ends, lens; float metres = Through(i.uv, way, ends, lens); if (lens.y > _WaterLevel) return 1; Light sun = GetMainLight();
                float below = max(0, _WaterLevel - ends.y); half3 left = WaterLeft(metres * 0.22) * lerp(1, WaterLeft(below * 0.35), smoothstep(0.45, -0.25, way.y)); half net = LightNet(ends.xz + sun.direction.xz * below, _Time.y) * exp(-below * 0.22) * exp(-metres * 0.12) * step(0.12, below);
                return half4(left * (1 + net * 1.7), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Glow" Tags { "LightMode" = "UniversalForward" } Cull Off ZWrite Off ZTest Always Blend One One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings i) : SV_Target
            {
                float3 way, ends, lens; float metres = Through(i.uv, way, ends, lens); if (lens.y > _WaterLevel) return 0; Light sun = GetMainLight(); half3 light = sun.color * saturate(sun.direction.y) + SampleSH(half3(0, 1, 0));
                half3 dark = WaterLeft(_WaterDeep * 0.22); half3 glow = WaterGlows * 1.7 * light * dark * (0.62 + 1.1 * smoothstep(-0.7, 0.9, way.y)) * (1 - WaterLeft(metres * 0.22));
                // Shafts of sun: the net of light on the surface, carried down along the sun's slant, gathered over the nearest metres of the line of sight.
                half shafts = 0; float jitter = InterleavedGradientNoise(i.clip.xy, 0), span = min(metres, 9); [unroll] for (int k = 0; k < 6; k++) { float at = (k + jitter) / 6 * span; float3 p = _WorldSpaceCameraPos + way * at; float down = _WaterLevel - p.y; float2 top = p.xz + sun.direction.xz / max(sun.direction.y, 0.25) * down; shafts += LightNet(top * 0.55, _Time.y * 0.8) * exp(-at * 0.22 - down * 0.18); }
                half towards = 0.35 + 0.65 * pow(saturate(dot(way, sun.direction) * 0.5 + 0.5), 2); return half4(glow + shafts / 6 * towards * sun.color * half3(0.10, 0.17, 0.12) * saturate(span * 0.5), 0);
            }
            ENDHLSL
        }
    }
}
