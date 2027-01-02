// Falling rain: some thousands of thin streaks in a box that goes with the eye and wraps round at its sides, so that the same few drops fill any place. None falls under a roof (_RainShelter).
Shader "OpenWorld/Rain"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.tonysebastian.openworld/Shaders/Wet.hlsl"
            float4 _RainFall;                   // which way and how fast the drops fall, metres a second; w: how far they have fallen since the start, in seconds
            float4 _RainHow;                    // x: share of the drops that fall, y: length of a streak in seconds, z: width in metres, w: strength
            float4x4 _RainShelter; float4 _RainShelterSize;     // into the box of the roof overhead, and its half size; x 0: no roof
            struct Attributes { float4 seed : POSITION; float2 corner : TEXCOORD0; };
            struct Varyings { float4 clip : SV_POSITION; float2 at : TEXCOORD0; half4 colour : TEXCOORD1; };
            static const float3 Box = float3(30, 18, 30);
            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0; float3 eye = _WorldSpaceCameraPos; float3 at = frac(v.seed.xyz + (_RainFall.xyz * _RainFall.w - eye) / Box); at = (at - 0.5) * Box + eye;
                float3 along = _RainFall.xyz * _RainHow.y * (0.7 + 0.6 * v.seed.w); float3 side = normalize(cross(along, at - eye)); float away = distance(at, eye);
                float3 p = at + along * (v.corner.y - 0.5) + side * (v.corner.x - 0.5) * _RainHow.z * (1 + away * 0.07); o.at = v.corner;
                float3 inside = abs(mul(_RainShelter, float4(at, 1)).xyz); bool dry = _RainShelterSize.x > 0 && all(inside < _RainShelterSize.xyz); bool none = frac(v.seed.w * 7.13) > _RainHow.x || dry || away < 0.6 || OpenToTheSky(at) < 0.5;
                half3 light = SampleSH(half3(0, 1, 0)) * 0.9 + _MainLightColor.rgb * 0.25; o.clip = none ? float4(0, 0, -10, 1) : TransformWorldToHClip(p); float fog = ComputeFogFactor(o.clip.z);
                o.colour = half4(MixFog(light, fog), _RainHow.w * saturate((away - 0.6) * 1.2) * saturate((15 - away) * 0.25)); return o;
            }
            half4 Frag(Varyings i) : SV_Target { float x = 1 - abs(i.at.x * 2 - 1), y = saturate(i.at.y * 4) * saturate((1 - i.at.y) * 2.2); return half4(i.colour.rgb, i.colour.a * x * y); }
            ENDHLSL
        }
    }
}
