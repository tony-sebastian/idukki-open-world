// Fish: many at once, each bent by its own swimming. The body is still at the head and swings most at the tail.
Shader "OpenWorld/Fish"
{
    Properties { _BaseMap ("Skin", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" }
        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST; CBUFFER_END
        UNITY_INSTANCING_BUFFER_START(Fish) UNITY_DEFINE_INSTANCED_PROP(float4, _Fish) UNITY_INSTANCING_BUFFER_END(Fish)          // which kind (row of the skin), where in its stroke (radians), how hard it swims, brightness
        struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings { float4 clip : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; float3 uvFog : TEXCOORD2; half bright : TEXCOORD3; };
        Varyings Vert(Attributes v)
        {
            Varyings o; UNITY_SETUP_INSTANCE_ID(v); float4 f = UNITY_ACCESS_INSTANCED_PROP(Fish, _Fish); float back = saturate(0.5 - v.position.z), swing = (0.012 + 0.11 * back * back) * f.z * sin(f.y - back * 4.6); v.position.x += swing; v.normal.z += swing * 2;
            o.world = TransformObjectToWorld(v.position.xyz); o.clip = TransformWorldToHClip(o.world); o.normal = TransformObjectToWorldNormal(v.normal); o.uvFog = float3(v.uv.x, v.uv.y * 0.5 + 0.5 * (1 - f.x), ComputeFogFactor(o.clip.z)); o.bright = f.w; return o;
        }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" } Cull Off
            HLSLPROGRAM
            #pragma multi_compile_instancing
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uvFog.xy); clip(c.a - 0.5); half3 n = normalize(i.normal) * (front ? 1 : -1); Light sun = GetMainLight(); half3 view = normalize(GetCameraPositionWS() - i.world), h = normalize(sun.direction + view);
                half3 lit = c.rgb * i.bright * (sun.color * saturate(dot(n, sun.direction) * 0.8 + 0.2) + SampleSH(n)) + sun.color * pow(saturate(dot(n, h)), 40) * 0.35; return half4(MixFog(lit, i.uvFog.z), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Depth" Tags { "LightMode" = "DepthOnly" } Cull Off ColorMask R
            HLSLPROGRAM
            #pragma multi_compile_instancing
            #pragma vertex Vert
            #pragma fragment Frag
            half Frag(Varyings i) : SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uvFog.xy).a - 0.5); return i.clip.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode" = "DepthNormals" } Cull Off
            HLSLPROGRAM
            #pragma multi_compile_instancing
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings i) : SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uvFog.xy).a - 0.5); return half4(normalize(i.normal), 0); }
            ENDHLSL
        }
    }
}
