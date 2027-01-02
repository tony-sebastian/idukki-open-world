// What stands at a junction (waiting shed, seat round a tree, well), and his own house with the wall round its yard. The colours of the first come from the one sheet of the shops, each from a flat patch of it. Over them lie here the unevenness of plaster, paint gone pale,
// streaks of rain from its top, green and red earth at its foot, all by where a point is on the thing itself: nothing but the sheet needs places for a picture.
Shader "OpenWorld/Stands"
{
    Properties
    {
        [MainTexture] _BaseMap ("The shops' sheet", 2D) = "white" {} [MainColor] _BaseColor ("Tint", Color) = (1,1,1,1) [NoScaleOffset] _MetallicGlossMap ("Metal, shade, -, smooth", 2D) = "white" {}
        [NoScaleOffset] _BumpMap ("Plaster", 2D) = "bump" {} [NoScaleOffset] _Plaster ("Plaster, its colour", 2D) = "gray" {} [NoScaleOffset] _Grime ("Dirt", 2D) = "gray" {} _Top ("Its height, metres", Float) = 3 _Smoothness ("Smoothness", Range(0,1)) = 0.5
        [ToggleUI] _ByPlace ("Its colour, too, by where it lies", Float) = 0 _Metres ("Of one picture", Float) = 1.5
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.tonysebastian.openworld/Shaders/Wet.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap); TEXTURE2D(_MetallicGlossMap); SAMPLER(sampler_MetallicGlossMap); TEXTURE2D(_Grime); SAMPLER(sampler_Grime); TEXTURE2D(_Plaster); SAMPLER(sampler_Plaster);
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST; half4 _BaseColor; float _Top, _Metres, _ByPlace; half _Smoothness;
        CBUFFER_END
        struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings { float4 clip : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; float2 uv : TEXCOORD2; float4 own : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
        Varyings Vert(Attributes v)
        {
            Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); o.world = TransformObjectToWorld(v.position.xyz); o.clip = TransformWorldToHClip(o.world);
            o.normal = TransformObjectToWorldNormal(v.normal); o.uv = v.uv; o.own = float4(v.position.xyz, ComputeFogFactor(o.clip.z)); return o;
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
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); half3 n = normalize(i.normal);
                half3 own = TransformWorldToObjectNormal(n), most = abs(own); bool side = most.x > most.y && most.x > most.z, top = !side && most.y > most.z; half upright = saturate(1.6 - 1.8 * most.y);
                float where = dot(TransformObjectToWorld(float3(0, 0, 0)).xz, float2(0.37, 0.61)); float2 metres = (side ? i.own.zy : top ? i.own.xz : i.own.xy); float2 moved = metres + where; float over = max(i.own.y, 0), under = max(_Top - i.own.y, 0);
                float2 on = _ByPlace > 0.5 ? moved / _Metres : i.uv; half3 paint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, on).rgb * _BaseColor.rgb; half4 mask = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, on);
                half stuff = 1 - mask.r; // what is metal keeps its face
                half2 relief = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, moved / _Metres)).xy * 0.8 * stuff; own += side ? half3(0, relief.y, relief.x) : top ? half3(relief.x, 0, relief.y) : half3(relief, 0); n = TransformObjectToWorldNormal(own);
                half4 broad = SAMPLE_TEXTURE2D(_Grime, sampler_Grime, moved / 3.7); half4 column = SAMPLE_TEXTURE2D(_Grime, sampler_Grime, float2((moved.x + (broad.b - 0.5) * 0.025) / 5.1, where * 0.31));
                half grey = dot(paint, half3(0.30, 0.59, 0.11)); paint = lerp(paint, lerp(paint, grey.xxx, 0.35) * 1.15 + 0.03, smoothstep(0.35, 0.95, broad.r) * 0.7 * stuff); half coat = SAMPLE_TEXTURE2D(_Plaster, sampler_Plaster, moved / _Metres).g; paint *= lerp(1, (0.72 + 0.36 * broad.b) * (0.7 + 0.55 * coat), stuff);
                half reach = smoothstep(0.42, 1.0, column.g) * smoothstep(0.30, 0.75, column.r); half streak = smoothstep(0, 1, (reach * 1.5 - under) / (0.5 + 0.6 * under)) * smoothstep(0.02, 0.5, reach) * (0.25 + 0.4 * broad.b) * upright;
                half damp = saturate(1.1 - over / (0.35 + 0.8 * broad.r)) * smoothstep(0.35, 0.85, broad.b * 0.35 + broad.r * 0.65) * upright, mud = saturate((0.16 + 0.40 * broad.g + 0.18 * broad.b - over) * 3.2) * lerp(0.45, 1, broad.b) * lerp(0.35, 0.75, upright) * stuff;
                paint = lerp(paint, paint * half3(0.32, 0.32, 0.27), streak); paint = lerp(paint, paint * half3(0.34, 0.37, 0.26) + half3(0.006, 0.010, 0.004), damp * 0.7); paint = lerp(paint, lerp(half3(0.20, 0.090, 0.045), half3(0.33, 0.17, 0.095), broad.b), mud); half dirty = saturate(max(max(streak, damp), mud));

                InputData d = (InputData)0; d.positionWS = i.world; d.normalWS = n; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.world); d.shadowCoord = TransformWorldToShadowCoord(i.world); d.fogCoord = i.own.w; d.bakedGI = SampleSH(n); d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.clip); d.shadowMask = 1;
                half wet = Rained(i.world, broad.r) * max(saturate(most.y * sign(own.y) * 1.6 - 0.4), max(0.8 * saturate(1 - over * 1.8) * upright, streak * 0.9)); paint *= 1 - 0.38 * wet * stuff; // as OpenWorld/Weathered
                SurfaceData s = (SurfaceData)0; s.albedo = paint; s.metallic = mask.r * (1 - dirty); s.smoothness = lerp(mask.a * _Smoothness * lerp(1, 0.45, dirty), 0.58, wet * 0.6); s.occlusion = mask.g; s.alpha = 1; half4 c = UniversalFragmentPBR(d, s); return half4(MixFog(c.rgb, i.own.w), 1);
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
