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
            struct Varyings { float4 clip : SV_POSITION; half4 colour : TEXCOORD0; float3 world : TEXCOORD1; half3 normal : TEXCOORD2; }; float4 _IdukkiNight;          // x: how much the lamps are on, y: how many have gone to bed
            float Chance(float3 p) { return frac(sin(dot(p, float3(12.9898, 78.233, 37.719))) * 43758.5453); }
            Varyings Vert(Attributes v) { Varyings o; o.world = TransformObjectToWorld(v.position.xyz); o.clip = TransformWorldToHClip(o.world); half3 n = TransformObjectToWorldNormal(v.normal); Light sun = GetMainLight(); o.colour = half4(v.colour.rgb * (SampleSH(n) + sun.color * saturate(dot(n, sun.direction))), ComputeFogFactor(o.clip.z)); o.normal = n; return o; }
            half4 Frag(Varyings i) : SV_Target
            {
                half3 c = MixFog(i.colour.rgb, i.colour.a);
                // At night a window here and there: from this far a lit house is a point of light, and more of it comes through the haze than of a wall.
                if (_IdukkiNight.x > 0.01 && abs(i.normal.y) < 0.5) { float along = dot(i.world.xz, float2(-i.normal.z, i.normal.x)); float3 cell = floor(float3(along / 3.1, i.world.y / 3.0, dot(i.world.xz, i.normal.xz) / 4)); float pick = Chance(cell); if (pick < lerp(0.52, 0.09, _IdukkiNight.y)) { half3 tone = frac(pick * 57) < 0.6 ? half3(1, 0.93, 0.80) : half3(1, 0.66, 0.34); c += tone * (_IdukkiNight.x * 1.5 * (0.35 + 0.65 * saturate(i.colour.a))); } }
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
