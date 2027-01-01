// A tree far off: one card that shows, out of 256 pictures of the real tree taken from all round and above, the three nearest to where one looks from, blended and each shifted by its depth. The pictures hold the
// colour of the leaves, which way each leaf faces and how deep it lies, so the light on a far hill follows the sun. Baked by Editor/World/FarTreeBaker.cs; from the owner's video of 2026-12-29 (references/owner-videos.md, 7).
Shader "Idukki/FarTree"
{
    Properties
    {
        [NoScaleOffset] _BaseMap ("Colour and cover", 2D) = "white" {} [NoScaleOffset] _FacingMap ("Facing and depth", 2D) = "bump" {}
        _Ball ("Middle and radius", Vector) = (0, 5, 0, 6) _Reach ("Half width, half height, views a side", Vector) = (4, 6, 16, 0) _Cutoff ("Cut", Range(0, 1)) = 0.4 _Through ("Light through the leaves", Float) = 0.55 [HideInInspector] _Stays ("Has no card in the forest", Float) = 0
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
        #include "IdukkiSwap.hlsl"
        #include "IdukkiLeafEdge.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_FacingMap); SAMPLER(sampler_FacingMap);
        // _Through stands outside the block on purpose: a shader that suits Unity's SRP Batcher is drawn by it, one tree at a time (26 000 draws, P-0061). So many trees go in one draw.
        CBUFFER_START(UnityPerMaterial) float4 _Ball, _Reach; half _Cutoff; CBUFFER_END half _Through;
        float _IdukkiFarViews;          // 1: only the nearest picture (Extra Low); otherwise three
        struct Attributes { float4 position : POSITION; float2 corner : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings
        {
            float4 clip : SV_POSITION; float4 a : TEXCOORD0, b : TEXCOORD1, c : TEXCOORD2;          // where in each picture (xy, -1 to 1), and how that moves with depth (zw)
            nointerpolation float4 cellsAB : TEXCOORD3; nointerpolation float4 cellC : TEXCOORD4;                 // which pictures; zw of the second: the weights of the first two
            float3 world : TEXCOORD5; half4 lampFog : TEXCOORD6; nointerpolation half handed : TEXCOORD7; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO
        };

        // The upper half of all directions, folded flat into a square and back.
        float2 Folded(float3 d) { float2 p = d.xz / (abs(d.x) + abs(d.y) + abs(d.z)); return float2(p.x + p.y, p.x - p.y) * 0.5 + 0.5; }
        float3 Unfolded(float2 uv) { float2 e = uv * 2 - 1, p = float2(e.x + e.y, e.x - e.y) * 0.5; return normalize(float3(p.x, 1 - abs(p.x) - abs(p.y), p.y)); }
        void Axes(float3 d, out float3 x, out float3 y) { x = normalize(cross(float3(0, 1, 0), d)); y = cross(d, x); }

        float4 InPicture(float2 cell, float3 p, float3 along)
        {
            float3 d = Unfolded(cell / (_Reach.z - 1)), x, y; Axes(d, x, y); float into = min(dot(along, d), -0.2); float3 q = p - along * (dot(p, d) / into);
            return float4(dot(q, x), dot(q, y), dot(along, x) / into, dot(along, y) / into);
        }

        // eye: from the middle of the tree to the one who looks, in the tree's own space; near is false for the sun, which looks from everywhere at once.
        Varyings Card(Attributes v, float3 eye, bool near)
        {
            Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); float3 d = normalize(eye), x, y; if (abs(d.y) > 0.9995) d = normalize(d + float3(0.03, 0, 0)); Axes(d, x, y);
            float level = sqrt(saturate(1 - d.y * d.y)); float3 p = (x * v.corner.x * _Reach.x + y * v.corner.y * (_Reach.y * level + _Reach.x * abs(d.y))) / _Ball.w;
            float3 along = near ? normalize(p - eye / _Ball.w) : -d, seen = normalize(float3(d.x, max(d.y, 0.001), d.z));
            float2 g = Folded(seen) * (_Reach.z - 1), f = min(floor(g), _Reach.z - 2), r = g - f; float2 one = f, two = f + (r.x > r.y ? float2(1, 0) : float2(0, 1)), three = f + 1; float3 w = float3(1 - max(r.x, r.y), abs(r.x - r.y), min(r.x, r.y));
            w *= w; w /= w.x + w.y + w.z;          // the nearest picture counts for more than its share: three in equal parts are a blur
            if (_IdukkiFarViews == 1) { w = w.x >= max(w.y, w.z) ? float3(1, 0, 0) : w.y >= w.z ? float3(0, 1, 0) : float3(0, 0, 1); }
            o.a = InPicture(one, p, along); o.b = InPicture(two, p, along); o.c = InPicture(three, p, along); o.cellsAB = float4(one, two); o.cellC = float4(three, w.xy);
            o.world = TransformObjectToWorld(_Ball.xyz + p * _Ball.w); o.handed = Handed(); return o;
        }
        Varyings ForEye(Attributes v)
        {
            UNITY_SETUP_INSTANCE_ID(v); float3 eye = TransformWorldToObject(GetCameraPositionWS()) - _Ball.xyz; bool near = unity_OrthoParams.w == 0; if (!near) eye = TransformWorldToObjectDir(-GetViewForwardDir(), false) * 1000;
            Varyings o = Card(v, eye, near); o.clip = TransformWorldToHClip(o.world); Gone(o.clip, o.handed); return o;
        }

        void Add(float4 at, float2 cell, half w, inout half4 colour, inout half3 facing)
        {
            if (w < 0.004) return; float2 size = 1 / _Reach.z, across = ddx(at.xy) * 0.5 * size, down = ddy(at.xy) * 0.5 * size, edge = float2(0.992, 0.992);
            float2 uv = (cell + clamp(at.xy, -edge, edge) * 0.5 + 0.5) * size; half4 f = SAMPLE_TEXTURE2D_GRAD(_FacingMap, sampler_FacingMap, uv, across, down); float2 there = at.xy + at.zw * (f.a * 2 - 1);
            uv = (cell + clamp(there, -edge, edge) * 0.5 + 0.5) * size; half4 c = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, uv, across, down); if (any(abs(there) > 1)) c.a = 0; f = SAMPLE_TEXTURE2D_GRAD(_FacingMap, sampler_FacingMap, uv, across, down);
            colour += half4(c.rgb * c.a, c.a) * w; facing += (f.rgb * 2 - 1) * (c.a * w);
        }
        half4 Seen(Varyings i, out half3 facing)
        {
            half4 colour = 0; facing = half3(0, 0.0001, 0); Add(i.a, i.cellsAB.xy, i.cellC.z, colour, facing); Add(i.b, i.cellsAB.zw, i.cellC.w, colour, facing); Add(i.c, i.cellC.xy, 1 - i.cellC.z - i.cellC.w, colour, facing);
            facing = TransformObjectToWorldNormal(facing); return colour;
        }
        half4 Tree(Varyings i, out half3 facing) { half4 colour = Seen(i, facing); clip(colour.a - _Cutoff); return half4(colour.rgb / colour.a, 1); }
        half4 TreeWithEdge(Varyings i, out half3 facing) { half4 colour = Seen(i, facing); half covered = LeafEdge(colour.a, _Cutoff); return half4(colour.rgb / max(colour.a, 0.001), covered); }
        #if defined(LOD_FADE_CROSSFADE)
        #define FADE(i) UNITY_SETUP_INSTANCE_ID(i); Swap(i.clip); OwnLeaves(i.clip, i.handed);
        #else
        #define FADE(i) UNITY_SETUP_INSTANCE_ID(i); OwnLeaves(i.clip, i.handed);
        #endif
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
            Varyings Vert(Attributes v) { Varyings o = ForEye(v); o.lampFog = half4(LampLight(o.world, half3(0, 1, 0)), ComputeFogFactor(o.clip.z)); return o; }
            half4 Frag(Varyings i) : SV_Target
            {
                half swap = 1; UNITY_SETUP_INSTANCE_ID(i); if (_AlphaToMaskAvailable != 0 && _IdukkiSwapAtOnce > 0.5) swap = SwapCover(i.clip) * OwnCover(i.clip, i.handed); else { FADE(i) } half3 n; half4 seen = TreeWithEdge(i, n); seen.a *= swap; clip(seen.a - 0.05); half3 leaf = seen.rgb; Light sun = GetMainLight(TransformWorldToShadowCoord(i.world)); half shade = sun.shadowAttenuation;
                half lit = saturate(dot(n, sun.direction) * 0.72 + 0.28), against = saturate(dot(GetWorldSpaceNormalizeViewDir(i.world), -sun.direction)); against *= against; half3 through = leaf * half3(1.15, 1.25, 0.45) * (against * against * _Through);
                half3 colour = leaf * (SampleSH(n) + i.lampFog.rgb) + (leaf * lit + through) * sun.color * shade; return half4(MixFog(colour, i.lampFog.w), seen.a);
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
            Varyings Vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v); Varyings o = Card(v, TransformWorldToObjectDir(_LightDirection, false), false); o.clip = TransformWorldToHClip(ApplyShadowBias(o.world, _LightDirection, _LightDirection));
                #if UNITY_REVERSED_Z
                o.clip.z = min(o.clip.z, UNITY_NEAR_CLIP_VALUE);
                #else
                o.clip.z = max(o.clip.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return o;
            }
            half4 Frag(Varyings i) : SV_Target { FADE(i) half3 n; Tree(i, n); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "Depth" Tags { "LightMode" = "DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex ForEye
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma instancing_options lodfade
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            half Frag(Varyings i) : SV_Target { FADE(i) half3 n; Tree(i, n); return i.clip.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex ForEye
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma instancing_options lodfade
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            half4 Frag(Varyings i) : SV_Target { FADE(i) half3 n; Tree(i, n); return half4(n, 0); }
            ENDHLSL
        }
    }
}
