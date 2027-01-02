// The off-road track: dry red earth, gravel, rock and mud on one mesh, mixed by its vertex colour (red mud, green rock, blue gravel, alpha wet). Rock and gravel come through
// where the ground is high, mud lies where it is low; wet ground is darker and shines.
Shader "OpenWorld/Trail"
{
    Properties
    {
        _Earth ("Earth", 2D) = "white" {} [Normal] _EarthN ("Earth normal", 2D) = "bump" {} _Mud ("Mud", 2D) = "white" {} [Normal] _MudN ("Mud normal", 2D) = "bump" {}
        _Rock ("Rock", 2D) = "white" {} [Normal] _RockN ("Rock normal", 2D) = "bump" {} _Gravel ("Gravel", 2D) = "white" {} [Normal] _GravelN ("Gravel normal", 2D) = "bump" {} _Grass ("Litter", 2D) = "white" {} [Normal] _GrassN ("Litter normal", 2D) = "bump" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_Earth); TEXTURE2D(_EarthN); TEXTURE2D(_Mud); TEXTURE2D(_MudN); TEXTURE2D(_Rock); TEXTURE2D(_RockN); TEXTURE2D(_Gravel); TEXTURE2D(_GravelN); TEXTURE2D(_Grass); TEXTURE2D(_GrassN); SAMPLER(sampler_Earth);
        struct Attributes { float4 position : POSITION; float3 normal : NORMAL; half4 colour : COLOR; float2 uv : TEXCOORD0; float2 green : TEXCOORD1; };
        struct Varyings { float4 clip : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; half4 colour : COLOR; float3 uvFog : TEXCOORD2; half green : TEXCOORD3; };
        Varyings Vert(Attributes v) { Varyings o; o.world = TransformObjectToWorld(v.position.xyz); o.clip = TransformWorldToHClip(o.world); o.normal = TransformObjectToWorldNormal(v.normal); o.colour = v.colour; o.green = v.green.x; o.uvFog = float3(v.uv, ComputeFogFactor(o.clip.z)); return o; }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.uvFog.xy; half3 e = SAMPLE_TEXTURE2D(_Earth, sampler_Earth, uv * 0.42).rgb, m = SAMPLE_TEXTURE2D(_Mud, sampler_Earth, uv * 0.55).rgb, r = SAMPLE_TEXTURE2D(_Rock, sampler_Earth, uv * 0.36).rgb, g = SAMPLE_TEXTURE2D(_Gravel, sampler_Earth, uv * 0.60).rgb;
                half4 w = half4(saturate(1 - i.colour.r - i.colour.g - i.colour.b), i.colour.rgb); half4 h = half4(dot(e, 0.34), dot(m, 0.2), dot(r, 0.5), dot(g, 0.42)) + w * 1.35; h = max(0, h - (max(max(h.x, h.y), max(h.z, h.w)) - 0.22)) * step(0.004, w + 0.0001); w = h / max(1e-3, h.x + h.y + h.z + h.w);
                half3 colour = e * w.x + m * half3(0.62, 0.50, 0.40) * w.y + r * half3(0.60, 0.55, 0.49) * w.z + g * w.w; half3 t = UnpackNormal(SAMPLE_TEXTURE2D(_EarthN, sampler_Earth, uv * 0.42)) * w.x + UnpackNormal(SAMPLE_TEXTURE2D(_MudN, sampler_Earth, uv * 0.55)) * w.y + UnpackNormal(SAMPLE_TEXTURE2D(_RockN, sampler_Earth, uv * 0.36)) * w.z + UnpackNormal(SAMPLE_TEXTURE2D(_GravelN, sampler_Earth, uv * 0.60)) * w.w;
                half4 litter = SAMPLE_TEXTURE2D(_Grass, sampler_Earth, uv * 0.40); half over = saturate((i.green * 1.5 - 0.25 + (dot(litter.rgb, 1) - dot(colour, 1)) * 0.5) * 2.2) * saturate(i.green * 3); colour = lerp(colour, litter.rgb * half3(0.92, 0.95, 0.70), over); t = lerp(t, UnpackNormal(SAMPLE_TEXTURE2D(_GrassN, sampler_Earth, uv * 0.40)), over);
                half wet = saturate((1 - over) * i.colour.a * (0.75 + 0.8 * w.y)); colour *= lerp(1, 0.52, wet); half3 n = normalize(i.normal + float3(t.x, 0, t.y) * lerp(1.1, 0.55, wet));          // the track is laid out flat, so its texture axes are the world's
                InputData d = (InputData)0; d.positionWS = i.world; d.normalWS = n; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.world); d.shadowCoord = TransformWorldToShadowCoord(i.world); d.fogCoord = i.uvFog.z; d.bakedGI = SampleSH(n); d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.clip); d.shadowMask = 1;
                SurfaceData s = (SurfaceData)0; s.albedo = colour; s.smoothness = lerp(0.10, 0.42, wet * wet); s.occlusion = 1; s.alpha = 1; half4 c = UniversalFragmentPBR(d, s); c.rgb = MixFog(c.rgb, i.uvFog.z); return half4(c.rgb, 1);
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
