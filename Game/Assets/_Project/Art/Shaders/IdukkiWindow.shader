// The windows of houses and shops: dark glass that mirrors the sky by day. At night some are lit, in the white of a tube or the yellow of a bulb, fewer the later it gets. The second texture coordinate gives every
// window its own number (Editor MeshBuilder.Windows): x picks it, 0 stands for something that is never lit.
Shader "Idukki/Window"
{
    Properties { _BaseColor ("Glass", Color) = (0.05,0.07,0.08,1) _Smoothness ("Smoothness", Range(0,1)) = 0.9 }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half4 _BaseColor; half _Smoothness;
        CBUFFER_END
        float4 _IdukkiNight;          // x: how much the lamps are on, y: how many have gone to bed
        struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float2 own : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings { float4 clip : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; float4 uvOwn : TEXCOORD2; half fog : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
        Varyings Vert(Attributes v) { Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); o.world = TransformObjectToWorld(v.position.xyz); o.clip = TransformWorldToHClip(o.world); o.normal = TransformObjectToWorldNormal(v.normal); o.uvOwn = float4(v.uv, v.own); o.fog = ComputeFogFactor(o.clip.z); return o; }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normal); InputData d = (InputData)0; d.positionWS = i.world; d.normalWS = n; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.world); d.shadowCoord = TransformWorldToShadowCoord(i.world); d.bakedGI = SampleSH(n); d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.clip); d.shadowMask = 1;
                SurfaceData s = (SurfaceData)0; s.albedo = _BaseColor.rgb; s.smoothness = _Smoothness; s.occlusion = 1; s.alpha = 1; half4 c = UniversalFragmentPBR(d, s); float own = i.uvOwn.z;
                if (own > 0.001 && _IdukkiNight.x > 0.01 && own < lerp(0.62, 0.10, _IdukkiNight.y))
                {
                    // A room behind it: lighter towards the top where the lamp hangs, a curtain drawn over part of some.
                    float pick = frac(own * 91.7), drawn = frac(own * 37.3); half3 tone = pick < 0.6 ? half3(1.0, 0.95, 0.84) : half3(1.0, 0.66, 0.33); half high = saturate(i.uvOwn.y / 1.2); half room = lerp(0.35, 1.0, high * high); half fold = 0.78 + 0.22 * sin(i.uvOwn.x * 42 + own * 60); half curtain = step(i.uvOwn.x, drawn * 1.5) * step(0.45, drawn); tone *= lerp(room, 0.55 * fold, curtain); c.rgb += tone * (_IdukkiNight.x * lerp(0.7, 1.5, frac(own * 13.1)));
                }
                c.rgb = MixFog(c.rgb, i.fog); return half4(c.rgb, 1);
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
            half4 Frag(Varyings i) : SV_Target { return half4(normalize(i.normal), 0); }
            ENDHLSL }
    }
}
