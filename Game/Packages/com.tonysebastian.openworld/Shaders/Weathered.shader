// Walls, bands, concrete and roofs that have stood in the rain for years: red earth splashed up from the ground, green and black where it stays wet, dark streaks under every ledge, paint that has gone pale in
// patches. All from one picture of dirt (Tools/assets/make_grime.py) and two numbers of each point (MeshBuilder: metres over the ground, metres under the top of its piece). Costs a picture more than URP's Lit.
Shader "OpenWorld/Weathered"
{
    Properties
    {
        [MainTexture] _BaseMap ("Colour", 2D) = "white" {} [MainColor] _BaseColor ("Paint", Color) = (1,1,1,1) [NoScaleOffset] _BumpMap ("Relief", 2D) = "bump" {} _BumpScale ("Relief strength", Float) = 1
        [NoScaleOffset] _MetallicGlossMap ("Metal, shade, -, smooth", 2D) = "white" {} [NoScaleOffset] _Grime ("Dirt", 2D) = "gray" {}
        _Mud ("Earth from the ground", Range(0,1)) = 0.8 _Damp ("Green and black low down", Range(0,1)) = 0.6 _Streaks ("Streaks under ledges", Range(0,1)) = 0.7 _Pale ("Paint gone pale", Range(0,1)) = 0.5
        _StreakColour ("Of the streaks", Color) = (0.10,0.10,0.085,1) _Mean ("As bright from far off", Range(0,1)) = 0.86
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
        float4 _BaseMap_ST; half4 _BaseColor, _StreakColour; half _BumpScale, _Mud, _Damp, _Streaks, _Pale, _Mean;
        CBUFFER_END
        struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float4 tangent : TANGENT; float2 uv : TEXCOORD0; float2 own : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings { float4 clip : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; half4 tangent : TEXCOORD2; float2 uv : TEXCOORD3; float3 own : TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
        Varyings Vert(Attributes v)
        {
            Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); o.world = TransformObjectToWorld(v.position.xyz); o.clip = TransformWorldToHClip(o.world);
            o.normal = TransformObjectToWorldNormal(v.normal); o.tangent = half4(TransformObjectToWorldDir(v.tangent.xyz), v.tangent.w * GetOddNegativeScale()); o.uv = v.uv; o.own = float3(v.own, ComputeFogFactor(o.clip.z)); return o;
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
                UNITY_SETUP_INSTANCE_ID(i); float2 uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw; half3 stuff = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb; half4 mask = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, uv);
                half3 relief = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), _BumpScale); half3 flat = normalize(i.normal); half upright = saturate(1.6 - 1.8 * abs(flat.y));
                // Each wall has its own piece of the picture: moved by where it stands.
                float own = dot(TransformObjectToWorld(float3(0, 0, 0)).xz, float2(0.37, 0.61)); float2 metres = i.uv + own; half4 broad = SAMPLE_TEXTURE2D(_Grime, sampler_Grime, metres / 5.3);
                half4 column = SAMPLE_TEXTURE2D(_Grime, sampler_Grime, float2((metres.x + (broad.b - 0.5) * 0.025) / 5.1, own * 0.31)); // the same from top to bottom: what runs down begins at the top
                float over = max(i.own.x, 0), under = max(i.own.y, 0);

                half3 paint = stuff * _BaseColor.rgb; half grey = dot(paint, half3(0.30, 0.59, 0.11));
                paint = lerp(paint, lerp(paint, grey.xxx, 0.45) * 1.12 + 0.03, smoothstep(0.35, 0.95, broad.r) * _Pale); paint *= lerp(1, 0.80 + 0.30 * broad.b, 0.7);
                
                // A tongue of water hangs from the edge above, each as long as its own, many together in some places and none in others.
                half reach = smoothstep(0.42, 1.0, column.g) * smoothstep(0.30, 0.75, column.r);
                half streak = smoothstep(0, 1, (reach * 2.9 - under) / (0.35 + 0.5 * under)) * smoothstep(0.02, 0.5, reach) * (0.35 + 0.5 * broad.b) * (1 - 0.08 * min(under, 6)) * upright; half ledge = exp(-under * 9) * 0.45 * upright;
                half damp = saturate(1.15 - over / (0.7 + 1.3 * broad.r)) * smoothstep(0.30, 0.80, broad.b * 0.35 + broad.r * 0.65) * upright;
                half mud = saturate((0.22 + 0.55 * broad.g + 0.20 * broad.b - over) * 3.2) * lerp(0.45, 1, broad.b) * upright;
                paint = lerp(paint, paint * _StreakColour.rgb * 3.2, saturate(streak + ledge) * _Streaks); paint = lerp(paint, paint * half3(0.34, 0.37, 0.26) + half3(0.006, 0.010, 0.004), damp * _Damp); paint = lerp(paint, lerp(half3(0.20, 0.090, 0.045), half3(0.33, 0.17, 0.095), broad.b), mud * _Mud);
                half dirty = saturate(max(max(streak * _Streaks, damp * _Damp), mud * _Mud));

                half3 across = cross(flat, i.tangent.xyz) * i.tangent.w; half3 n = normalize(TransformTangentToWorld(relief, half3x3(i.tangent.xyz, across, flat)));
                InputData d = (InputData)0; d.positionWS = i.world; d.normalWS = n; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.world); d.shadowCoord = TransformWorldToShadowCoord(i.world); d.fogCoord = i.own.z; d.bakedGI = SampleSH(n); d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.clip); d.shadowMask = 1;
                half wet = Rained(i.world, broad.r) * max(saturate(flat.y * 1.6 - 0.4), max(0.8 * saturate(1 - over * 1.8), streak * 0.9)); paint *= 1 - 0.38 * wet; // rain falls on what looks up; of a wall it wets the foot, where it splashes, and where it runs down
                SurfaceData s = (SurfaceData)0; s.albedo = paint; s.metallic = mask.r * (1 - dirty); s.smoothness = lerp(mask.a * lerp(1, 0.45, dirty), 0.58, wet * 0.6); s.occlusion = mask.g; s.alpha = 1; half4 c = UniversalFragmentPBR(d, s); return half4(MixFog(c.rgb, i.own.z), 1);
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
