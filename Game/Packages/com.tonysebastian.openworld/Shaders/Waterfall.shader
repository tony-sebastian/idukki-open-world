// Falling water: torn sheets that run faster the further they have fallen, close at the lip and broken into ropes and drops below.
// The mesh (Editor/World/Waterfall.cs) gives metres across in uv.x and seconds since the lip in uv.y, so that a streak falls as water does;
// in the colour: red how much of the way it has fallen, green the way to the sheet's edge, blue which sheet it is.
Shader "OpenWorld/Waterfall"
{
    Properties { _Patterns ("Water patterns", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Waterfall" Tags { "LightMode" = "UniversalForward" } Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Patterns); SAMPLER(sampler_Patterns);
            CBUFFER_START(UnityPerMaterial) float4 _Patterns_ST; CBUFFER_END
            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; half4 colour : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 clip : SV_POSITION; float3 world : TEXCOORD0; half4 colour : COLOR; float3 uvFog : TEXCOORD1; half3 normal : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vert(Attributes v)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); VertexPositionInputs p = GetVertexPositionInputs(v.position.xyz);
                o.clip = p.positionCS; o.world = p.positionWS; o.colour = v.colour; o.normal = TransformObjectToWorldNormal(v.normal); o.uvFog = float3(v.uv, ComputeFogFactor(p.positionCS.z)); return o;
            }

            half Foam(float2 p) { return SAMPLE_TEXTURE2D(_Patterns, sampler_Patterns, p).g; }
            half Soft(float2 p) { return SAMPLE_TEXTURE2D(_Patterns, sampler_Patterns, p).b; }

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                float time = _Time.y, fallen = i.colour.r, since = i.uvFog.y - time; float across = i.uvFog.x + (Soft(float2(i.uvFog.x * 0.07, since * 0.16)) - 0.5) * (0.5 + 1.6 * fallen);
                half ropes = Soft(float2(across * 0.33, since * 0.22 + i.colour.b)), threads = Foam(float2(across * 0.26 + i.colour.b, since * 0.55)), fine = Foam(float2(across * 0.71, since * 1.35 + 0.4)), gusts = Soft(float2(i.colour.b * 3.1, since * 0.30));
                half water = ropes * 0.75 + threads * 0.55 + fine * 0.35 + gusts * 0.25; half whole = lerp(1.15, 0.62, smoothstep(0.0, 0.9, fallen)); half edge = smoothstep(0.0, 0.10 + 0.55 * fallen, i.colour.g + (threads - 0.5) * 0.35);
                half here = smoothstep(1.02 - whole, 1.42 - whole, water) * edge; here *= 1 - 0.55 * smoothstep(0.88, 1.0, fallen);          // its foot is lost in the spray
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world)); half3 n = normalize(i.normal) * (front ? 1 : -1); half through = saturate(dot(n, sun.direction)) * 0.65 + 0.35; half3 lit = sun.color * sun.shadowAttenuation * through + SampleSH(half3(0, 1, 0)) * 1.05;
                half3 c = lit * lerp(half3(0.40, 0.46, 0.44), half3(0.74, 0.77, 0.77), saturate(threads * 0.7 + fine * 0.6 + fallen * 0.35)); c = MixFog(c, i.uvFog.z); return half4(c, here * 0.94);
            }
            ENDHLSL
        }
    }
}
