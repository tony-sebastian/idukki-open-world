// Skin. Light does not stop at the surface of it: it goes in, is scattered, and comes out a few millimetres on, red the furthest. So the edge between light and shade is soft and warm, never grey and hard as on clay, and a
// little of the light gets into every shadow's rim. Done with sums alone (each colour's light reaches round by its own amount), no blur of the picture and no second look: it costs what URP's Lit does, on phones too. Two
// highlights, a broad one of the skin and a small one of the oil on it. After Eric Penner's look-up picture ("Pre-Integrated Skin Shading", 2011), whose curve these sums follow.
Shader "OpenWorld/Skin"
{
    Properties
    {
        [MainTexture] _BaseMap ("Colour", 2D) = "white" {} [MainColor] _BaseColor ("Of his own", Color) = (1,1,1,1) [NoScaleOffset] _BumpMap ("Relief", 2D) = "bump" {} _BumpScale ("Relief strength", Float) = 1
        _Smoothness ("Smooth", Range(0,1)) = 0.26 _Depth ("How far light goes in", Range(0,1)) = 0.6 _Oil ("Oil on it", Range(0,1)) = 0.12 [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Cull [_Cull]
        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST; half4 _BaseColor; half _BumpScale, _Smoothness, _Depth, _Oil, _Cull;
        CBUFFER_END
        struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float4 tangent : TANGENT; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings { float4 clip : SV_POSITION; float3 world : TEXCOORD0; half4 normalFog : TEXCOORD1; half4 tangent : TEXCOORD2; float2 uv : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
        Varyings Vert(Attributes v)
        {
            Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); o.world = TransformObjectToWorld(v.position.xyz); o.clip = TransformWorldToHClip(o.world);
            o.normalFog = half4(TransformObjectToWorldNormal(v.normal), ComputeFogFactor(o.clip.z)); o.tangent = half4(TransformObjectToWorldDir(v.tangent.xyz), v.tangent.w * GetOddNegativeScale()); o.uv = v.uv * _BaseMap_ST.xy + _BaseMap_ST.zw; return o;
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
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            // How far each colour reaches round the edge into the shade.
            static const half3 Reaches = half3(0.36, 0.12, 0.06);

            half3 Lit(Light light, half3 colour, half3 n, half3 broad, half3 view, BRDFData skin, BRDFData oil)
            {
                half3 round = Reaches * _Depth; half towards = dot(broad, light.direction), sharp = dot(n, light.direction);          // red feels the large shape, blue every pore
                half3 facing = half3(lerp(sharp, towards, 0.75), lerp(sharp, towards, 0.35), sharp); half3 lit = saturate((facing + round) / (1 + round)); lit *= lit * 0.25 + 0.75;
                half shade = light.shadowAttenuation; half3 inShade = half3(lerp(shade, sqrt(shade), 0.55 * _Depth), lerp(shade, sqrt(shade), 0.15 * _Depth), shade);
                half3 c = colour * lit * inShade; half direct = saturate(sharp) * shade;
                c += (skin.specular * DirectBRDFSpecular(skin, n, light.direction, view) + oil.specular * DirectBRDFSpecular(oil, n, light.direction, view) * _Oil) * direct; return c * light.color * light.distanceAttenuation;
            }

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 colour = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb; half3 broad = normalize(i.normalFog.xyz) * (front ? 1 : -1), across = cross(broad, i.tangent.xyz) * i.tangent.w;
                half3 n = normalize(TransformTangentToWorld(UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _BumpScale), half3x3(i.tangent.xyz, across, broad)));
                InputData inputData = (InputData)0; inputData.positionWS = i.world; inputData.normalWS = n; inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.world); inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.clip); half3 view = inputData.viewDirectionWS;
                BRDFData skin, oil; half alpha = 1; half3 gloss = 0.028 * saturate(dot(colour, half3(0.3, 0.6, 0.1)) * 9);          // short hair on the head and beard throw light all ways: no sheen where it is dark
                InitializeBRDFData(colour, 0, gloss, _Smoothness, alpha, skin); InitializeBRDFData(colour, 0, gloss, saturate(_Smoothness + 0.28), alpha, oil); skin.specular = oil.specular = gloss;
                AmbientOcclusionFactor hidden = GetScreenSpaceAmbientOcclusion(inputData.normalizedScreenSpaceUV); half3 warm = pow(max(hidden.indirectAmbientOcclusion, 0.01), lerp(1, half3(0.55, 0.85, 1.0), _Depth));
                // From all round: red as if the face were smoother than it is.
                half3 around = half3(SampleSH(lerp(n, broad, 0.75)).r, SampleSH(lerp(n, broad, 0.3)).g, SampleSH(n).b); half graze = Pow4(1 - saturate(dot(n, view)));
                half3 c = colour * around * warm + GlossyEnvironmentReflection(reflect(-view, n), skin.perceptualRoughness, hidden.indirectAmbientOcclusion) * lerp(gloss.g, gloss.g * 4, graze);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world)); sun.color *= hidden.directAmbientOcclusion; c += Lit(sun, colour, n, broad, view, skin, oil);
            #if defined(_ADDITIONAL_LIGHTS)
                uint lights = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lights)
                    Light light = GetAdditionalLight(lightIndex, i.world, half4(1, 1, 1, 1)); c += Lit(light, colour, n, broad, view, skin, oil);
                LIGHT_LOOP_END
            #endif
                return half4(MixFog(c, i.normalFog.w), 1);
            }
            ENDHLSL
        }
        Pass { Name "ShadowCaster" Tags { "LightMode" = "ShadowCaster" } ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex VertShadow
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            Varyings VertShadow(Attributes v)
            {
                Varyings o = Vert(v);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 towards = normalize(_LightPosition - o.world);
            #else
                float3 towards = _LightDirection;
            #endif
                o.clip = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.world, o.normalFog.xyz, towards))); return o;
            }
            half4 Frag(Varyings i) : SV_Target { return 0; }
            ENDHLSL }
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
