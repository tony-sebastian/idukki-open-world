// A house from some sixty metres on, all of one stuff: its paints are colours of the points, so walls, pillars, wood and iron are one draw where they were six to nine.
// The points' colours are kept as square roots, for eight bits to be enough in the dark. Their fourth part says what it is: 1 painted, 0.5 a tiled roof (it keeps its picture), 0 a window.
// Windows light up at night by the same numbers as those of the near shape (IdukkiWindow).
Shader "OpenWorld/Far House"
{
    Properties { [NoScaleOffset] _Tiles ("Tiles of a roof, as a share of their mean colour", 2D) = "gray" {} _TilesPerMetre ("Tiles a metre", Float) = 0.6 _TilesMean ("Their mean", Color) = (0.5,0.5,0.5,1) [NoScaleOffset] _Grime ("Dirt, as on the near shape", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.tonysebastian.openworld/Shaders/Wet.hlsl"
        TEXTURE2D(_Tiles); SAMPLER(sampler_Tiles); TEXTURE2D(_Grime); SAMPLER(sampler_Grime);
        CBUFFER_START(UnityPerMaterial)
        half4 _TilesMean; float _TilesPerMetre;
        CBUFFER_END
        float4 _WorldNight;          // x: how much the lamps are on, y: how many have gone to bed
        struct Attributes { float4 position : POSITION; float3 normal : NORMAL; half4 colour : COLOR; float2 uv : TEXCOORD0; float2 own : TEXCOORD1; float2 heights : TEXCOORD2; };
        struct Varyings { float4 clip : SV_POSITION; float3 world : TEXCOORD0; half4 normalFog : TEXCOORD1; half4 colour : TEXCOORD2; float3 uvOwn : TEXCOORD3; float4 wall : TEXCOORD4; };
        Varyings Vert(Attributes v)
        {
            Varyings o;
            o.world = TransformObjectToWorld(v.position.xyz);
            o.clip = TransformWorldToHClip(o.world);
            o.normalFog = half4(TransformObjectToWorldNormal(v.normal), ComputeFogFactor(o.clip.z));
            o.colour = half4(v.colour.rgb * v.colour.rgb, v.colour.a);
            o.uvOwn = float3(v.uv * _TilesPerMetre, v.own.x);
            o.wall = float4((v.uv + dot(TransformObjectToWorld(float3(0, 0, 0)).xz, float2(0.37, 0.61))) / float2(5.1, 5.3), v.heights);          // the same piece of dirt as on the near shape (IdukkiWeathered)
            return o;
        }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normalFog.xyz);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world), i.world, half4(1, 1, 1, 1));
                half3 albedo = i.colour.rgb;
                half roof = saturate(1 - abs(i.colour.a - 0.5) * 4);
                half3 tiles = SAMPLE_TEXTURE2D(_Tiles, sampler_Tiles, i.uvOwn.xy).rgb / _TilesMean.rgb;
                albedo *= lerp(1, tiles, roof);
                // What years of rain have done to a wall, in one look: streaks under its top, green and earth at its foot.
                half upright = saturate(1.6 - 1.8 * abs(n.y)) * step(0.9, i.colour.a) * step(0.02, i.wall.z + i.wall.w); half4 dirt = SAMPLE_TEXTURE2D(_Grime, sampler_Grime, i.wall.xy); float over = max(i.wall.z, 0), under = max(i.wall.w, 0);
                half2 column = SAMPLE_TEXTURE2D(_Grime, sampler_Grime, float2(i.wall.x, dot(TransformObjectToWorld(float3(0, 0, 0)).xz, float2(0.37, 0.61)) * 0.31)).rg; half reach = smoothstep(0.42, 1.0, column.g) * smoothstep(0.30, 0.75, column.r); // as OpenWorld/Weathered, close by
                half streak = smoothstep(0, 1, (reach * 2.9 - under) / (0.35 + 0.5 * under)) * smoothstep(0.02, 0.5, reach), foot = saturate(1.1 - over / 1.3) * smoothstep(0.25, 0.75, dirt.r);
                albedo = lerp(albedo, albedo * half3(1.10, 1.09, 1.06) * (0.88 + 0.24 * dirt.r), upright); albedo *= 1 - upright * streak * 0.55; albedo = lerp(albedo, albedo * half3(0.42, 0.42, 0.32) + half3(0.020, 0.012, 0.006), foot * upright * 0.6);
                albedo *= 1 - 0.30 * Rained(i.world, dirt.r) * max(saturate(n.y * 1.6 - 0.4), upright * max(0.8 * saturate(1 - over * 1.8), streak * 0.9)); // as the near walls (OpenWorld/Weathered)
                half3 c = albedo * (SampleSH(n) + sun.color * (saturate(dot(n, sun.direction)) * sun.shadowAttenuation * sun.distanceAttenuation));
                half glass = step(i.colour.a, 0.2);
                half3 view = GetWorldSpaceNormalizeViewDir(i.world);
                half edge = 1 - saturate(dot(n, view));
                c += glass * SampleSH(reflect(-view, n)) * (0.04 + 0.5 * edge * edge * edge * edge);
                if (glass * i.uvOwn.z > 0.001 && _WorldNight.x > 0.01 && i.uvOwn.z < lerp(0.62, 0.10, _WorldNight.y))
                {
                    half3 tone = frac(i.uvOwn.z * 91.7) < 0.6 ? half3(1.0, 0.95, 0.84) : half3(1.0, 0.66, 0.33);
                    c += tone * (_WorldNight.x * 0.65 * lerp(0.7, 1.5, frac(i.uvOwn.z * 13.1)));          // 0.65: a room is darker at the foot of its window
                }
                return half4(MixFog(c, i.normalFog.w), 1);
            }
            ENDHLSL
        }
        Pass { Name "Depth" Tags { "LightMode" = "DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half Frag(Varyings i) : SV_Target { return i.clip.z; }
            ENDHLSL }
        Pass { Name "DepthNormals" Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings i) : SV_Target { return half4(normalize(i.normalFog.xyz), 0); }
            ENDHLSL }
    }
}
