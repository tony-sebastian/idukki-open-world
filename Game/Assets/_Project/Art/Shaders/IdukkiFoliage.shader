// Leaves of trees, shrubs and far pictures of trees: pictures with holes, seen from both sides. Cheaper than the full lit shader, and closer to leaves: the crown is lit as one soft volume
// (its normals are those of a round crown), light comes through the leaves when one looks towards the sun, and the wind moves them.
Shader "Idukki/Foliage"
{
    Properties
    {
        _BaseMap ("Leaves", 2D) = "white" {} _BaseColor ("Tint", Color) = (1, 1, 1, 1) _Cutoff ("Cut", Range(0, 1)) = 0.35 _Wind ("Wind", Float) = 1 _Through ("Light through the leaves", Float) = 0.55 [HideInInspector] _Stays ("Has no card in the forest", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "IdukkiLamps.hlsl"
        #include "IdukkiTreeShape.hlsl"
        #include "IdukkiSwap.hlsl"
        #include "IdukkiLeafEdge.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        // _Through stands outside the block on purpose: a shader that suits Unity's SRP Batcher is drawn by it, one tree at a time (26 000 draws, P-0061). So many trees go in one draw.
        CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST; half4 _BaseColor; half _Cutoff, _Wind; CBUFFER_END half _Through;
        struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0, joint : TEXCOORD1, limb : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; half3 normal : TEXCOORD2; half4 lightFog : TEXCOORD3; nointerpolation half handed : TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
        // The whole tree leans and comes back, more the higher; the sprays flutter each in its own time.
        float3 Blown(float3 p, float3 local) { float2 root = float2(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m23); float t = _Time.y, high = saturate(local.y * 0.06) * _Wind, crown = high * high * 4; float3 wind = WindAt(root);          // the whole tree leans with the gusts, slowly rocking back; its leaves tremble as much as it blows where they are
            float rock = 1 + 0.35 * sin(t * 1.3 + WindDice(root) * 6.28), flutter = sin(t * 5.2 + dot(p, float3(1.3, 0.9, 1.7))) * 0.030 * _Wind * WindAt(p.xz).z * saturate(length(local.xz)); return p + float3(wind.x * 0.20 * crown * rock + flutter, flutter * 0.6, wind.y * 0.20 * crown * rock - flutter); }
        // From one level of detail to the next both are drawn for a while, each in the points the other leaves out.
        #if defined(LOD_FADE_CROSSFADE)
        #define FADE(i) UNITY_SETUP_INSTANCE_ID(i); Swap(i.clip); OwnLeaves(i.clip, i.handed);
        #else
        #define FADE(i) OwnLeaves(i.clip, i.handed);
        #endif
        void Cut(float2 uv) { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a - _Cutoff); }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" } AlphaToMask On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma instancing_options lodfade
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            Varyings Vert(Attributes v) { Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); TreePoint p = Grown(v.position.xyz, v.normal, 0, v.joint, v.limb); o.handed = Handed(); o.world = Blown(TransformObjectToWorld(p.at), p.at); o.clip = TransformWorldToHClip(o.world); o.uv = TRANSFORM_TEX(v.uv, _BaseMap); o.normal = TransformObjectToWorldNormal(p.facing); o.lightFog = half4(SampleSH(o.normal) + LampLight(o.world, o.normal), ComputeFogFactor(o.clip.z)); Gone(o.clip, o.handed); return o; }
            half4 Frag(Varyings i) : SV_Target
            {
                half swap = 1; UNITY_SETUP_INSTANCE_ID(i); if (_AlphaToMaskAvailable != 0 && _IdukkiSwapAtOnce > 0.5) swap = SwapCover(i.clip) * OwnCover(i.clip, i.handed); else { FADE(i) } half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); half covered = LeafEdge(c.a, _Cutoff) * swap; clip(covered - 0.05); half3 leaf = c.rgb * _BaseColor.rgb; Light sun = GetMainLight(TransformWorldToShadowCoord(i.world)); half shade = sun.shadowAttenuation;
                half lit = saturate(dot(normalize(i.normal), sun.direction) * 0.72 + 0.28), against = saturate(dot(GetWorldSpaceNormalizeViewDir(i.world), -sun.direction)); against *= against; half3 through = leaf * half3(1.15, 1.25, 0.45) * (against * against * _Through);
                // Leaves of the tropics are waxed: those that lie right for it throw the sun back as it is, white; the bright ones of the picture are those.
                half3 half_ = SafeNormalize(sun.direction + GetWorldSpaceNormalizeViewDir(i.world)); half wax = pow(saturate(dot(normalize(i.normal), half_)), 9) * saturate(c.g * 5 - 0.35) * 0.055;
                half3 colour = leaf * i.lightFog.rgb + (leaf * lit + through + wax) * sun.color * shade; return half4(MixFog(colour, i.lightFog.w), covered);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Shadow" Tags { "LightMode" = "ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma instancing_options lodfade
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            float3 _LightDirection;
            Varyings Vert(Attributes v) { Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); TreePoint p = Grown(v.position.xyz, v.normal, 0, v.joint, v.limb); o.handed = Handed(); float3 w = Blown(TransformObjectToWorld(p.at), p.at); o.clip = TransformWorldToHClip(ApplyShadowBias(w, _LightDirection, _LightDirection));
                #if UNITY_REVERSED_Z
                o.clip.z = min(o.clip.z, UNITY_NEAR_CLIP_VALUE);
                #else
                o.clip.z = max(o.clip.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap); Gone(o.clip, o.handed); return o; }
            half4 Frag(Varyings i) : SV_Target { FADE(i) Cut(i.uv); return 0; }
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
            Varyings Vert(Attributes v) { Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); TreePoint p = Grown(v.position.xyz, v.normal, 0, v.joint, v.limb); o.handed = Handed(); o.clip = TransformWorldToHClip(Blown(TransformObjectToWorld(p.at), p.at)); o.uv = TRANSFORM_TEX(v.uv, _BaseMap); Gone(o.clip, o.handed); return o; }
            half Frag(Varyings i) : SV_Target { FADE(i) Cut(i.uv); return i.clip.z; }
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
            Varyings Vert(Attributes v) { Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); TreePoint p = Grown(v.position.xyz, v.normal, 0, v.joint, v.limb); o.handed = Handed(); o.clip = TransformWorldToHClip(Blown(TransformObjectToWorld(p.at), p.at)); o.uv = TRANSFORM_TEX(v.uv, _BaseMap); o.normal = TransformObjectToWorldNormal(p.facing); Gone(o.clip, o.handed); return o; }
            half4 Frag(Varyings i) : SV_Target { FADE(i) Cut(i.uv); return half4(normalize(i.normal), 0); }
            ENDHLSL
        }
    }
}
