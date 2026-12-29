// The photographed sky, and in front of it the cloud that bad weather brings: a grey ceiling with slow, heavy shapes in it that closes as _Cloud goes from 0 to 1. At 0 it is the photograph alone.
Shader "Idukki/Sky"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Sky photograph (latitude and longitude)", 2D) = "grey" {}
        _Exposure ("Exposure", Range(0, 4)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); float _Exposure; float4 _SkyWeather;         // x: how closed the cloud is, y: how dark, z: lightning, w: time the clouds have drifted
            struct Varyings { float4 clip : SV_POSITION; float3 dir : TEXCOORD0; };
            Varyings Vert(float4 position : POSITION) { Varyings o; o.clip = TransformObjectToHClip(position.xyz); o.dir = position.xyz; return o; }
            float Hash(float2 p) { p = frac(p * float2(123.34, 345.45)); p += dot(p, p + 34.345); return frac(p.x * p.y); }
            float Noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y); }
            float Heap(float2 p) { float s = 0, a = 0.5; for (int k = 0; k < 5; k++) { s += a * Noise(p); p = mul(float2x2(1.6, 1.2, -1.2, 1.6), p) + 17.3; a *= 0.5; } return s; }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir); float2 uv = float2(0.5 - atan2(d.z, d.x) * 0.15915494, 1 - acos(clamp(d.y, -1, 1)) * 0.31830989);
                // The seam where the longitude jumps would pick the smallest mip: the size of a step is taken from the direction instead.
                half3 sky = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0).rgb * 0.983 * _Exposure;
                float shut = _SkyWeather.x;
                if (shut > 0.004)
                {
                    float up = max(d.y, 0) + 0.10; float2 at = d.xz / up; float heap = Heap(at * 0.9 + _SkyWeather.w * float2(0.012, 0.007)); float fine = Heap(at * 2.7 - _SkyWeather.w * float2(0.009, 0.013));
                    float thick = saturate(heap * 0.75 + fine * 0.35); half3 grey = lerp(half3(0.74, 0.79, 0.83), half3(0.33, 0.37, 0.41), smoothstep(0.35, 0.72, thick)); half3 low = half3(0.70, 0.74, 0.76); grey = lerp(low, grey, smoothstep(0.02, 0.32, d.y));
                    grey *= lerp(1.0, 0.42, _SkyWeather.y); grey += _SkyWeather.z * half3(0.75, 0.80, 1.0) * (0.35 + 0.9 * (1 - thick));
                    // It closes from the thickest places outwards.
                    float cover = smoothstep(1.02 - shut * 1.25, 1.02 - shut * 1.25 + 0.30, thick); cover = lerp(cover, 1, smoothstep(0.55, 0.95, shut)); sky = lerp(sky, grey, cover);
                }
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
}
