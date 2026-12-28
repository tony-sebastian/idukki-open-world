// The houses of a square of the world that is not loaded, all of them one plain shape: painted walls and roofs as colours of the points, sun, sky and haze, nothing else.
Shader "Idukki/Far Town"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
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
            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; half4 colour : COLOR; };
            struct Varyings { float4 clip : SV_POSITION; half4 colour : TEXCOORD0; };
            Varyings Vert(Attributes v) { Varyings o; o.clip = TransformObjectToHClip(v.position.xyz); half3 n = TransformObjectToWorldNormal(v.normal); Light sun = GetMainLight(); o.colour = half4(v.colour.rgb * (SampleSH(n) + sun.color * saturate(dot(n, sun.direction))), ComputeFogFactor(o.clip.z)); return o; }
            half4 Frag(Varyings i) : SV_Target { return half4(MixFog(i.colour.rgb, i.colour.a), 1); }
            ENDHLSL
        }
    }
}
