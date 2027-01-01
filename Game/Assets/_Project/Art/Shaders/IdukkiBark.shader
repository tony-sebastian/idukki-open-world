// Trunks and stems of trees and shrubs. Not URP's own lit shader, because Unity's SRP Batcher takes every shader that suits it and then draws one trunk at a time (P-0061):
// _Rough stands outside the block on purpose, so that all trunks of a kind near one another go in one draw.
Shader "Idukki/Bark"
{
    Properties { _BaseMap ("Bark", 2D) = "white" {} [Normal] _BumpMap ("Relief", 2D) = "bump" {} _BaseColor ("Tint", Color) = (1, 1, 1, 1) _Rough ("How deep the relief is", Float) = 1 [HideInInspector] _Stays ("Has no card in the forest", Float) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "IdukkiLamps.hlsl"
        #include "IdukkiSwap.hlsl"
        #include "IdukkiTreeShape.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST; half4 _BaseColor; CBUFFER_END half _Rough;
        struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float4 tangent : TANGENT; float2 uv : TEXCOORD0, joint : TEXCOORD1, limb : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; half3 normal : TEXCOORD2; half4 tangent : TEXCOORD3; half4 lightFog : TEXCOORD4; nointerpolation half handed : TEXCOORD5; UNITY_VERTEX_INPUT_INSTANCE_ID };
        #if defined(LOD_FADE_CROSSFADE)
        #define FADE(i) UNITY_SETUP_INSTANCE_ID(i); Swap(i.clip); OwnLeaves(i.clip, i.handed);
        #else
        #define FADE(i) OwnLeaves(i.clip, i.handed);
        #endif
        Varyings Vert(Attributes v)
        {
            Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); TreePoint p = Grown(v.position.xyz, v.normal, v.tangent.xyz, v.joint, v.limb); o.handed = Handed();
            o.world = TransformObjectToWorld(p.at); o.clip = TransformWorldToHClip(o.world); o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
            o.normal = TransformObjectToWorldNormal(p.facing); o.tangent = half4(TransformObjectToWorldDir(p.along), v.tangent.w * GetOddNegativeScale());
            o.lightFog = half4(SampleSH(o.normal) + LampLight(o.world, o.normal), ComputeFogFactor(o.clip.z)); Gone(o.clip, o.handed); return o;
        }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma instancing_options lodfade
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            half4 Frag(Varyings i) : SV_Target
            {
                FADE(i) half3 bark = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb, relief = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _Rough);
                half3 across = cross(i.normal, i.tangent.xyz) * i.tangent.w, n = normalize(i.tangent.xyz * relief.x + across * relief.y + i.normal * relief.z);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world)); half lit = saturate(dot(n, sun.direction)) * sun.shadowAttenuation;
                half3 colour = bark * (i.lightFog.rgb * (0.6 + 0.4 * relief.z) + lit * sun.color); return half4(MixFog(colour, i.lightFog.w), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Shadow" Tags { "LightMode" = "ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex Cast
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma instancing_options lodfade
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            Varyings Cast(Attributes v)
            {
                Varyings o = Vert(v); o.clip = TransformWorldToHClip(ApplyShadowBias(o.world, o.normal, _LightDirection));
                #if UNITY_REVERSED_Z
                o.clip.z = min(o.clip.z, UNITY_NEAR_CLIP_VALUE);
                #else
                o.clip.z = max(o.clip.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                Gone(o.clip, o.handed); return o;
            }
            half4 Frag(Varyings i) : SV_Target { FADE(i) return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "Depth" Tags { "LightMode" = "DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma instancing_options lodfade
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            half Frag(Varyings i) : SV_Target { FADE(i) return i.clip.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma instancing_options lodfade
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            half4 Frag(Varyings i) : SV_Target { FADE(i) return half4(normalize(i.normal), 0); }
            ENDHLSL
        }
    }
}
