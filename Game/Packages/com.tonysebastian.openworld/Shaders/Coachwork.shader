// The painted bodies of vehicles, and their wheels: plain paint that gathers red earth from below. _Dirt (0 to 1) is set for each vehicle by Vehicles/VehicleDirt; the earth lies thickest low down and behind
// the wheels, in splashes, and is dull where the paint shines.
Shader "OpenWorld/Coachwork"
{
    Properties { _BaseColor ("Paint", Color) = (1,1,1,1) [Toggle(_PICTURE)] _Picture ("Painted with a picture", Float) = 0 [NoScaleOffset] _BaseMap ("The picture", 2D) = "white" {}
        [HDR] _EmissionColor ("Light of the lamps inside, in the evening", Color) = (0,0,0,1)
        _Smoothness ("Smoothness", Range(0,1)) = 0.7 _Metallic ("Metallic", Range(0,1)) = 0 _DirtFrom ("Clean above, metres", Float) = 1.1 _DirtSpan ("Fades over, metres", Float) = 1.3 _DirtHigh ("Share of it that gets above there", Range(0,1)) = 1 _Dirt ("Dirt", Range(0,1)) = 0
        _Cloth ("Creases, if it is cloth", Range(0,1)) = 0 [NoScaleOffset] _Creases ("Of cloth, 1.3 m: it is stretched", 2D) = "bump" {} }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.tonysebastian.openworld/Shaders/Wet.hlsl"
        TEXTURE2D(_Creases); SAMPLER(sampler_Creases); TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
        half4 _BaseColor, _EmissionColor; half _Picture, _Smoothness, _Metallic; float _DirtFrom, _DirtSpan, _DirtHigh; half _Dirt, _Cloth;
        CBUFFER_END
        struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings { float4 clip : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; float4 own : TEXCOORD2; float2 uv : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
        Varyings Vert(Attributes v) { Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); o.world = TransformObjectToWorld(v.position.xyz); o.clip = TransformWorldToHClip(o.world); o.normal = TransformObjectToWorldNormal(v.normal); o.own = float4(v.position.xyz, ComputeFogFactor(o.clip.z)); o.uv = v.uv; return o; }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma shader_feature_local_fragment _PICTURE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            float Hash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float Noise(float3 x) { float3 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f); return lerp(lerp(lerp(Hash(i), Hash(i + float3(1,0,0)), f.x), lerp(Hash(i + float3(0,1,0)), Hash(i + float3(1,1,0)), f.x), f.y), lerp(lerp(Hash(i + float3(0,0,1)), Hash(i + float3(1,0,1)), f.x), lerp(Hash(i + float3(0,1,1)), Hash(i + float3(1,1,1)), f.x), f.y), f.z); }
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); half dirt = 0; half3 paint = _BaseColor.rgb; half smooth = _Smoothness, metal = _Metallic;
            #if _PICTURE
                paint *= SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
            #endif
                if (_Dirt > 0.004)
                {
                    float3 p = i.own.xyz; float broad = Noise(p * float3(2.3, 3.1, 1.7)), fine = Noise(p * 13), splash = Noise(p * float3(31, 19, 31)); float low = saturate((_DirtFrom - p.y) / max(0.05, _DirtSpan));          // 0 high up, 1 at the bottom
                    dirt = saturate((_Dirt * (0.35 + 1.5 * low) + (broad - 0.5) * 0.55 + (fine - 0.5) * 0.30 - 0.18) * 1.7) * smoothstep(0, 0.12, _Dirt); dirt = max(dirt, smoothstep(0.80 - 0.45 * _Dirt * low, 0.86, splash) * _Dirt * low); dirt *= 0.93 * lerp(_DirtHigh, 1, saturate(low * 3));
                    half3 earth = lerp(half3(0.235, 0.105, 0.050), half3(0.36, 0.20, 0.115), fine * 0.6 + splash * 0.4); paint = lerp(paint, earth, dirt); smooth = lerp(smooth, 0.12, saturate(dirt * 1.4)); metal *= 1 - dirt;
                }
                half3 n = normalize(i.normal);
                if (_Cloth > 0.004) // a hood, a seat: creases laid on from the side it faces most, by where it is on the vehicle; no places for a picture are needed
                {
                    half3 own = TransformWorldToObjectNormal(n), most = abs(own); bool side = most.x > most.y && most.x > most.z, top = !side && most.y > most.z;
                    float2 on = (side ? i.own.zy : top ? i.own.xz : i.own.xy) / 1.3; half2 crease = UnpackNormal(SAMPLE_TEXTURE2D(_Creases, sampler_Creases, on)).xy * _Cloth;
                    own += side ? half3(0, crease.y, crease.x) : top ? half3(crease.x, 0, crease.y) : half3(crease, 0); n = TransformObjectToWorldNormal(own);
                    half worn = SAMPLE_TEXTURE2D_BIAS(_Creases, sampler_Creases, on * 0.31, 3).x; paint *= 0.75 + 0.5 * worn + _Cloth * 0.9 * (crease.x + crease.y); // bleached by the sun in patches, lighter along the creases
                }
                InputData d = (InputData)0; d.positionWS = i.world; d.normalWS = n; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.world); d.shadowCoord = TransformWorldToShadowCoord(i.world); d.fogCoord = i.own.w; d.bakedGI = SampleSH(n); d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.clip); d.shadowMask = 1;
                half rained = Rained(i.world, 0.5) * saturate(0.25 + 0.9 * i.normal.y); paint *= 1 - rained * (_Cloth > 0.004 ? 0.35 : dirt * 0.4); smooth = lerp(smooth, max(smooth, _Cloth > 0.004 ? 0.45 : 0.82), rained * 0.8); // water stands on paint; cloth and earth drink it
                SurfaceData s = (SurfaceData)0; s.albedo = paint; s.metallic = metal; s.smoothness = smooth; s.occlusion = 1; s.alpha = 1; s.emission = paint * _EmissionColor.rgb; half4 c = UniversalFragmentPBR(d, s); c.rgb = MixFog(c.rgb, i.own.w); return half4(c.rgb, 1);
            }
            ENDHLSL
        }
        Pass { Name "ShadowCaster" Tags { "LightMode" = "ShadowCaster" } ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex VertShadow
            #pragma fragment Frag
            #pragma multi_compile_instancing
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
                o.clip = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.world, o.normal, towards))); return o;
            }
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
            half4 Frag(Varyings i) : SV_Target { return half4(normalize(i.normal), 0); }
            ENDHLSL }
    }
}
