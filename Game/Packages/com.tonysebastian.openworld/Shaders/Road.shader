// Tar and earth roads, dry and in the rain. The wet darkens them; water gathers where they lie flat and a little low (one picture of clouds says where), brown on earth; the sky and what stands by the road are mirrored in
// it (Unity's own screen reflections on computers, the sky alone on phones), rings of drops spread in it while it rains. How wet: _WorldWet, how hard it rains: _WorldRain (World/Weather). Dry it costs what URP's Lit does.
Shader "OpenWorld/Road"
{
    Properties
    {
        [MainTexture] _BaseMap ("Colour", 2D) = "white" {} [MainColor] _BaseColor ("Tint", Color) = (1,1,1,1) [NoScaleOffset] _BumpMap ("Relief", 2D) = "bump" {} _BumpScale ("Relief strength", Float) = 1
        [NoScaleOffset] _MetallicGlossMap ("Metal, shade, -, smooth", 2D) = "white" {} [NoScaleOffset] _Grime ("Clouds", 2D) = "gray" {}
        _Drinks ("How much darker when wet", Range(0,1)) = 0.5 _Puddles ("How much of it stands under water", Range(0,1)) = 0.35 _Soup ("Colour of the water", Color) = (0.02,0.02,0.018,1) _Clouded ("How little one sees through it", Range(0,1)) = 0.3
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.tonysebastian.openworld/Shaders/Wet.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap); TEXTURE2D(_MetallicGlossMap); SAMPLER(sampler_MetallicGlossMap); TEXTURE2D(_Grime); SAMPLER(sampler_Grime);
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST; half4 _BaseColor, _Soup; half _BumpScale, _Drinks, _Puddles, _Clouded;
        CBUFFER_END
        struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float4 tangent : TANGENT; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings { float4 clip : SV_POSITION; float3 world : TEXCOORD0; half4 normalFog : TEXCOORD1; half4 tangent : TEXCOORD2; float2 uv : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
        Varyings Vert(Attributes v)
        {
            Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); o.world = TransformObjectToWorld(v.position.xyz); o.clip = TransformWorldToHClip(o.world);
            o.normalFog = half4(TransformObjectToWorldNormal(v.normal), ComputeFogFactor(o.clip.z)); o.tangent = half4(TransformObjectToWorldDir(v.tangent.xyz), v.tangent.w * GetOddNegativeScale()); o.uv = v.uv; return o;
        }
        // How deep a point lies under the water of a puddle, 0 to 1. Only where the road is level; the first of it comes after some rain.
        half Under(float3 world, half3 flat)
        {
            half fill = _WorldPools * _Puddles; if (fill < 0.01) return 0;
            half low = SAMPLE_TEXTURE2D(_Grime, sampler_Grime, world.xz / 13.7).r * 0.65 + SAMPLE_TEXTURE2D(_Grime, sampler_Grime, world.zx / 4.9).r * 0.35; half level = smoothstep(0.9965, 0.9992, flat.y); return smoothstep(0, 0.09, low - (0.78 - fill * 0.45)) * level * OpenToTheSky(world);
        }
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
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _SCREEN_SPACE_REFLECTION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            // One drop in each square of a net: a ring that grows and fades, at a time and place of its own.
            half2 Ring(float2 p, float time)
            {
                float2 cell = floor(p), dice = frac(sin(float2(dot(cell, float2(127.1, 311.7)), dot(cell, float2(269.5, 183.3)))) * 43758.5); float t = frac(time + dice.x); float2 to = frac(p) - 0.5 - (dice - 0.5) * 0.5; float away = length(to);
                return to / max(away, 0.01) * sin((away - t * 0.42) * 46) * saturate(1 - abs(away - t * 0.42) * 14) * (1 - t);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw; half3 colour = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb * _BaseColor.rgb; half4 mask = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, uv);
                half3 relief = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), _BumpScale), flat = normalize(i.normalFog.xyz); half smooth_ = mask.a;
                UNITY_BRANCH if (max(_WorldWet, _WorldPools) > 0.01)
                {
                    half under = Under(i.world, flat), wet = max(Rained(i.world, SAMPLE_TEXTURE2D(_Grime, sampler_Grime, i.world.xz / 13.7).r), under); colour *= lerp(1, 1 - _Drinks, wet); smooth_ = lerp(smooth_, 0.62, wet * 0.75); relief.xy *= 1 - 0.35 * wet;
                    if (under > 0.004)
                    {
                        colour = lerp(colour, _Soup.rgb, under * _Clouded); smooth_ = lerp(smooth_, 0.96, saturate(under * 2)); relief.xy *= 1 - under;
                        if (_WorldRain > 0.01) relief.xy += (Ring(i.world.xz * 5.1, _Time.y * 1.3) + Ring(i.world.zx * 3.7 + 0.5, _Time.y * 1.1)) * 0.13 * under * saturate(_WorldRain * 1.5) * saturate(1.4 - distance(i.world, _WorldSpaceCameraPos) / 22);
                    }
                }
                half3 across = cross(flat, i.tangent.xyz) * i.tangent.w, n = normalize(TransformTangentToWorld(relief, half3x3(i.tangent.xyz, across, flat)));
                InputData d = (InputData)0; d.positionWS = i.world; d.normalWS = n; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.world); d.shadowCoord = TransformWorldToShadowCoord(i.world); d.fogCoord = i.normalFog.w; d.bakedGI = SampleSH(n); d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.clip); d.shadowMask = 1;
                SurfaceData s = (SurfaceData)0; s.albedo = colour; s.metallic = mask.r; s.smoothness = smooth_; s.occlusion = mask.g; s.alpha = 1; half4 c = UniversalFragmentPBR(d, s); return half4(MixFog(c.rgb, i.normalFog.w), 1);
            }
            ENDHLSL
        }
        Pass { Name "ShadowCaster" Tags { "LightMode" = "ShadowCaster" } ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex VertShadow
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            Varyings VertShadow(Attributes v) { Varyings o = Vert(v); o.clip = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.world, o.normalFog.xyz, _LightDirection))); return o; }
            half4 Frag(Varyings i) : SV_Target { return 0; }
            ENDHLSL }
        Pass { Name "Depth" Tags { "LightMode" = "DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            half Frag(Varyings i) : SV_Target { return i.clip.z; }
            ENDHLSL }
        Pass { Name "DepthNormals" Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            // In w how smooth it is: that is where the screen reflections look, and only puddles and very wet tar have any.
            half4 Frag(Varyings i) : SV_Target { half3 flat = normalize(i.normalFog.xyz); return half4(flat, max(_WorldWet, _WorldPools) > 0.01 ? lerp(Rained(i.world, 0.5) * 0.45, 0.96, saturate(Under(i.world, flat) * 2)) : 0); }
            ENDHLSL }
    }
}
