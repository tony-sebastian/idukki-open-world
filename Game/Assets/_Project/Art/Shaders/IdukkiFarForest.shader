// All trees further off than those the terrain draws one by one: a stretch of forest is one shape, a card for each tree, whatever its kind (the owner's phone, 2026-12-31: going through the trees one by one
// took the processor 38 of 60 milliseconds, P-0074). The pictures are those of IdukkiFarTree at half their size, all kinds in one array. Baked by Editor/World/FarForestBaker.cs.
Shader "Idukki/FarForest"
{
    Properties
    {
        [NoScaleOffset] _Colours ("Colour and cover, a kind each", 2DArray) = "white" {} [NoScaleOffset] _Facings ("Facing and depth", 2DArray) = "bump" {}
        _Cutoff ("Cut", Range(0, 1)) = 0.4 _Through ("Light through the leaves", Float) = 0.55
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        HLSLINCLUDE
        #pragma target 3.5
        #pragma require 2darray
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "IdukkiLeafEdge.hlsl"
        TEXTURE2D_ARRAY(_Colours); SAMPLER(sampler_Colours); TEXTURE2D_ARRAY(_Facings); SAMPLER(sampler_Facings);
        CBUFFER_START(UnityPerMaterial) half _Cutoff, _Through; CBUFFER_END
        #define KINDS 32
        #define SIDE 16.0
        #define CELL 128.0
        float4 _IdukkiForestBall[KINDS];          // of each kind: middle and radius
        float4 _IdukkiForestReach[KINDS];         // half width, half height
        float4 _IdukkiForestRange;                // cells nearer than this are drawn tree by tree; trees further than that not at all; beyond the third one picture instead of three, a third of the work; in metres
        float4 _IdukkiForestEye;                  // where he stood when it was last looked which cells are near
        float _IdukkiFarViews;                    // 1: only the nearest picture (Extra Low); otherwise three
        struct Attributes { float4 foot : POSITION; float4 tree : TEXCOORD0; };          // where it stands; how far turned, its width and height against the kind's, and four times its kind and the corner
        struct Varyings
        {
            float4 clip : SV_POSITION; float4 a : TEXCOORD0, b : TEXCOORD1, c : TEXCOORD2;
            nointerpolation float4 cellsAB : TEXCOORD3; nointerpolation float4 cellC : TEXCOORD4; float3 world : TEXCOORD5; nointerpolation float4 turnKindFog : TEXCOORD6;
        };

        float2 Folded(float3 d) { float2 p = d.xz / (abs(d.x) + abs(d.y) + abs(d.z)); return float2(p.x + p.y, p.x - p.y) * 0.5 + 0.5; }
        float3 Unfolded(float2 uv) { float2 e = uv * 2 - 1, p = float2(e.x + e.y, e.x - e.y) * 0.5; return normalize(float3(p.x, 1 - abs(p.x) - abs(p.y), p.y)); }
        void Axes(float3 d, out float3 x, out float3 y) { x = normalize(cross(float3(0, 1, 0), d)); y = cross(d, x); }
        float4 InPicture(float2 cell, float3 p, float3 along)
        {
            float3 d = Unfolded(cell / (SIDE - 1)), x, y; Axes(d, x, y); float into = min(dot(along, d), -0.2); float3 q = p - along * (dot(p, d) / into);
            return float4(dot(q, x), dot(q, y), dot(along, x) / into, dot(along, y) / into);
        }
        float3 Turned(float3 v, float2 t) { return float3(v.x * t.y + v.z * t.x, v.y, v.z * t.y - v.x * t.x); }          // t: sine and cosine
        float3 TurnedBack(float3 v, float2 t) { return float3(v.x * t.y - v.z * t.x, v.y, v.z * t.y + v.x * t.x); }

        bool CellIsNear(float3 at, float3 inWorld)          // Rules/World/TreeCells.Near, word for word
        {
            float2 eye = _IdukkiForestEye.xz - (inWorld - at).xz, gap = max(abs(eye - (floor(at.xz / CELL) + 0.5) * CELL) - CELL * 0.5, 0); return dot(gap, gap) < _IdukkiForestRange.x * _IdukkiForestRange.x;
        }

        Varyings ForEye(Attributes v)
        {
            Varyings o = (Varyings)0; float3 foot = TransformObjectToWorld(v.foot.xyz), from = GetCameraPositionWS(); float away = distance(foot, from);
            if (away > _IdukkiForestRange.y || CellIsNear(v.foot.xyz, foot)) { o.clip = float4(2, 2, 2, 1); return o; }
            int code = (int)round(v.tree.w), kind = code >> 2, which = code & 3; float2 corner = float2(which == 1 || which == 2 ? 1 : -1, which >= 2 ? 1 : -1), t; sincos(v.tree.x, t.x, t.y);
            float4 ball = _IdukkiForestBall[kind], reach = _IdukkiForestReach[kind]; float3 size = v.tree.yzy;
            float3 eye = TurnedBack(from - foot, t) / size - ball.xyz, d = normalize(eye), x, y; if (abs(d.y) > 0.9995) d = normalize(d + float3(0.03, 0, 0)); Axes(d, x, y);
            float level = sqrt(saturate(1 - d.y * d.y)); float3 p = (x * corner.x * reach.x + y * corner.y * (reach.y * level + reach.x * abs(d.y))) / ball.w;
            float3 along = normalize(p - eye / ball.w), seen = normalize(float3(d.x, max(d.y, 0.001), d.z));
            float2 g = Folded(seen) * (SIDE - 1), f = min(floor(g), SIDE - 2), r = g - f; float2 one = f, two = f + (r.x > r.y ? float2(1, 0) : float2(0, 1)), three = f + 1; float3 w = float3(1 - max(r.x, r.y), abs(r.x - r.y), min(r.x, r.y));
            w *= w; w /= w.x + w.y + w.z;
            if (_IdukkiFarViews == 1 || away > _IdukkiForestRange.z) { w = w.x >= max(w.y, w.z) ? float3(1, 0, 0) : w.y >= w.z ? float3(0, 1, 0) : float3(0, 0, 1); }
            o.a = InPicture(one, p, along); o.b = InPicture(two, p, along); o.c = InPicture(three, p, along); o.cellsAB = float4(one, two); o.cellC = float4(three, w.xy);
            o.world = foot + Turned((ball.xyz + p * ball.w) * size, t); o.clip = TransformWorldToHClip(o.world); o.turnKindFog = float4(t, kind, ComputeFogFactor(o.clip.z)); return o;
        }

        void Add(float4 at, float2 cell, float kind, half w, inout half4 colour, inout half3 facing)
        {
            if (w < 0.004) return; float2 size = 1 / SIDE, across = ddx(at.xy) * 0.5 * size, down = ddy(at.xy) * 0.5 * size, edge = float2(0.984, 0.984);
            float2 uv = (cell + clamp(at.xy, -edge, edge) * 0.5 + 0.5) * size; half4 f = SAMPLE_TEXTURE2D_ARRAY_GRAD(_Facings, sampler_Facings, uv, kind, across, down); float2 there = at.xy + at.zw * (f.a * 2 - 1);
            uv = (cell + clamp(there, -edge, edge) * 0.5 + 0.5) * size; half4 c = SAMPLE_TEXTURE2D_ARRAY_GRAD(_Colours, sampler_Colours, uv, kind, across, down); if (any(abs(there) > 1)) c.a = 0; f = SAMPLE_TEXTURE2D_ARRAY_GRAD(_Facings, sampler_Facings, uv, kind, across, down);
            colour += half4(c.rgb * c.a, c.a) * w; facing += (f.rgb * 2 - 1) * (c.a * w);
        }
        half4 Seen(Varyings i, out half3 facing)
        {
            half4 colour = 0; facing = half3(0, 0.0001, 0); float kind = i.turnKindFog.z;
            Add(i.a, i.cellsAB.xy, kind, i.cellC.z, colour, facing); Add(i.b, i.cellsAB.zw, kind, i.cellC.w, colour, facing); Add(i.c, i.cellC.xy, kind, 1 - i.cellC.z - i.cellC.w, colour, facing);
            facing = normalize(Turned(facing, i.turnKindFog.xy)); return colour;
        }
        half4 Tree(Varyings i, out half3 facing) { half4 colour = Seen(i, facing); clip(colour.a - _Cutoff); return half4(colour.rgb / colour.a, 1); }
        half4 TreeWithEdge(Varyings i, out half3 facing) { half4 colour = Seen(i, facing); half covered = LeafEdge(colour.a, _Cutoff); return half4(colour.rgb / max(colour.a, 0.001), covered); }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" } AlphaToMask On
            HLSLPROGRAM
            #pragma vertex ForEye
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            half4 Frag(Varyings i) : SV_Target
            {
                half3 n; half4 seen = TreeWithEdge(i, n); half3 leaf = seen.rgb; Light sun = GetMainLight(TransformWorldToShadowCoord(i.world)); half shade = sun.shadowAttenuation;
                half lit = saturate(dot(n, sun.direction) * 0.72 + 0.28), against = saturate(dot(GetWorldSpaceNormalizeViewDir(i.world), -sun.direction)); against *= against; half3 through = leaf * half3(1.15, 1.25, 0.45) * (against * against * _Through);
                half3 colour = leaf * SampleSH(n) + (leaf * lit + through) * sun.color * shade; return half4(MixFog(colour, i.turnKindFog.w), seen.a);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Depth" Tags { "LightMode" = "DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex ForEye
            #pragma fragment Frag
            half Frag(Varyings i) : SV_Target { half3 n; Tree(i, n); return i.clip.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex ForEye
            #pragma fragment Frag
            half4 Frag(Varyings i) : SV_Target { half3 n; Tree(i, n); return half4(n, 0); }
            ENDHLSL
        }
    }
}
