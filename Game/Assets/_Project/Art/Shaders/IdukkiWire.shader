// Wires: each is a ribbon without width that turns to the eye and is never drawn thinner than a point of the picture. What it is too thin for, it is paler: so a wire of eight millimetres neither
// breaks into dots nor grows thick far off. The way it runs lies in its normal, which side of it in its first texture place, how thick it is in the second. Made by Editor/World/ElectricLines.
Shader "Idukki/Wire"
{
    Properties { _BaseColor ("Colour", Color) = (0.10, 0.11, 0.12, 1) }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "IdukkiWind.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _BaseColor; CBUFFER_END
            struct Attributes { float4 position : POSITION; float3 way : NORMAL; float3 side : TEXCOORD0; }; // side: -1 or 1; half its thickness, in metres; how freely it hangs, 0 at the posts
            struct Varyings { float4 clip : SV_POSITION; half4 colourFog : TEXCOORD0; half alpha : TEXCOORD1; };
            Varyings Vert(Attributes v)
            {
                Varyings o; float3 world = TransformObjectToWorld(v.position.xyz), way = TransformObjectToWorldDir(v.way);
                float3 wind = WindAt(world.xz); world.xz += wind.xy * v.side.z * 0.05 * (0.6 + 0.4 * sin(_Time.y * 1.7 + world.x * 0.1));
                float3 eye = world - GetCameraPositionWS(); float away = length(eye), point_ = away * 1.1 / (_ScreenParams.y * max(UNITY_MATRIX_P._m11 * sign(UNITY_MATRIX_P._m11), 0.1)); // half a point of the picture, there
                float half_ = max(v.side.y, point_); world += normalize(cross(way, eye)) * v.side.x * half_; o.clip = TransformWorldToHClip(world);
                half3 up = normalize(cross(way, cross(half3(0, 1, 0), way) + half3(0, 0, 1e-4))); Light sun = GetMainLight();
                o.colourFog = half4(_BaseColor.rgb * (SampleSH(up) + sun.color * saturate(abs(dot(up, sun.direction)) * 0.6)), ComputeFogFactor(o.clip.z)); o.alpha = saturate(v.side.y / half_) * 0.85 + 0.15; o.alpha *= saturate(3 - away / 130); return o;
            }
            half4 Frag(Varyings i) : SV_Target { return half4(MixFog(i.colourFog.rgb, i.colourFog.w), i.alpha * _BaseColor.a); }
            ENDHLSL
        }
    }
}
