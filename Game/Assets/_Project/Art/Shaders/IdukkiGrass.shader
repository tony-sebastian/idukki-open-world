// Clumps of grass, ferns and small herbs (Tools/blender/make_grass.py): cards with pictures, drawn many at a time. The foot goes over into the ground in scattered points, not in a line; towards the
// end of the range they thin out, each clump for itself and never smaller: shrinking, they were seen to grow out of the ground as one rode (P-0109); every clump has its own green; the wind bends it, more at the tip.
Shader "Idukki/Grass"
{
    Properties { _BaseMap ("Grass", 2D) = "white" {} _BaseColor ("Tint", Color) = (1, 1, 1, 1) _Cutoff ("Cut", Range(0, 1)) = 0.38 }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "IdukkiLamps.hlsl"
        #include "IdukkiWind.hlsl"
        #include "IdukkiLeafEdge.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); float _GrassReach;          // how far grass is drawn, set by QualityLevels; 0: not known, no shrinking
        float _GrassWider;          // most levels have fewer clumps, each so much wider that the ground is as covered; 0: as they were made
        CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST; half4 _BaseColor; half _Cutoff; CBUFFER_END
        struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; half3 normal : TEXCOORD2; half4 lightFog : TEXCOORD3; half4 tint : TEXCOORD4; UNITY_VERTEX_OUTPUT_STEREO };
        float Chance(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
        float3 Placed(Attributes v, out float2 root, out half there)
        {
            float4x4 m = GetObjectToWorldMatrix(); float3 foot = float3(m._m03, m._m13, m._m23); root = foot.xz; float3 p = TransformObjectToWorld(v.position.xyz) - foot; float away = distance(foot, _WorldSpaceCameraPos);
            // Every clump has a lot of its own, which says where between half the range and its end it goes, over a tenth of the range.
            float goes = lerp(0.55, 0.98, Chance(floor(root * 5.3) + 0.5)) * _GrassReach; there = _GrassReach > 1 ? saturate((goes - away) / (_GrassReach * 0.12)) : 1; if (there <= 0) p = 0; p.xz *= 1 + _GrassWider; float high = saturate(p.y * 1.6); high *= high; float t = _Time.y;
            float3 wind = WindAt(root); float2 bend = wind.xy * 0.42 * high; float down = dot(bend, bend); p.y -= down / max(0.15, p.y) * 0.5;          // a blade that leans over does not grow longer
            p.xz += bend + sin(t * 14 + p.zx * 9 + WindDice(root) * 6.28) * 0.014 * wind.z * high; return foot + p;
        }
        half CutAt(float2 uv, float4 clipAt) { float noise = InterleavedGradientNoise(clipAt.xy, 0); return lerp(_Cutoff, 0.12 + noise * 0.8, saturate(1 - frac(uv.y * 2) * 9)); }
        void Cut(float2 uv, float4 clipAt) { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a - CutAt(uv, clipAt)); }
        // A clump that is going covers less and less of each point, or of the points where a chip takes one sample.
        half Thinned(half covered, half there, float4 clipAt)
        {
            half noise = InterleavedGradientNoise(clipAt.xy, 0); if (_AlphaToMaskAvailable == 0) { clip(there - noise - 0.001); return covered; }
            covered *= saturate(there + (noise - 0.5) * 0.25 * step(there, 0.99)); clip(covered - 0.05); return covered;
        }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" } AlphaToMask On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); float2 root; half there; o.world = Placed(v, root, there); o.clip = TransformWorldToHClip(o.world); o.uv = v.uv; o.normal = normalize(lerp(TransformObjectToWorldNormal(v.normal), half3(0, 1, 0), 0.6)); o.lightFog = half4(SampleSH(o.normal) + LampLight(o.world, o.normal), ComputeFogFactor(o.clip.z));
                float a = Chance(floor(root * 1.7)), b = 0.5 + 0.5 * sin(root.x * 0.053 + sin(root.y * 0.041) * 2.1); o.tint.rgb = lerp(half3(0.86, 0.96, 0.92), half3(1.22, 1.10, 0.72), saturate(b * 0.7 + a * 0.4 - 0.15)) * lerp(0.86, 1.1, frac(a * 7.3)); o.tint.a = there; return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half4 blade = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); half covered = Thinned(LeafEdge(blade.a, CutAt(i.uv, i.clip)), i.tint.a, i.clip); half3 leaf = blade.rgb * _BaseColor.rgb * i.tint.rgb; Light sun = GetMainLight(TransformWorldToShadowCoord(i.world)); half high = saturate(frac(i.uv.y * 2) * 1.6);
                half lit = saturate(dot(i.normal, sun.direction) * 0.7 + 0.3), against = saturate(dot(GetWorldSpaceNormalizeViewDir(i.world), -sun.direction)); half3 through = leaf * half3(1.1, 1.2, 0.4) * against * against * 0.6;
                half3 colour = (leaf * i.lightFog.rgb + (leaf * lit + through) * sun.color * sun.shadowAttenuation) * lerp(0.55, 1, high); return half4(MixFog(colour, i.lightFog.w), covered);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Depth" Tags { "LightMode" = "DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            Varyings Vert(Attributes v) { Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); float2 root; half there; o.clip = TransformWorldToHClip(Placed(v, root, there)); o.uv = v.uv; o.tint = there; return o; }
            half Frag(Varyings i) : SV_Target { Cut(i.uv, i.clip); Thinned(1, i.tint.a, i.clip); return i.clip.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            Varyings Vert(Attributes v) { Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); float2 root; half there; o.clip = TransformWorldToHClip(Placed(v, root, there)); o.uv = v.uv; o.tint = there; o.normal = half3(0, 1, 0); return o; }
            half4 Frag(Varyings i) : SV_Target { Cut(i.uv, i.clip); Thinned(1, i.tint.a, i.clip); return half4(0, 1, 0, 0); }
            ENDHLSL
        }
    }
}
