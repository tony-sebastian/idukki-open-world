// What water has kept dark: laid over rock, it only darkens and tints what is under it, by the colour of each point. So the wet strip beside a waterfall has no edge.
Shader "OpenWorld/WetRock"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-60" }
        Pass
        {
            Name "Wet"
            Tags { "LightMode" = "UniversalForward" }
            Blend DstColor Zero
            ZWrite Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Point { float4 at : POSITION; half4 tint : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Seen { float4 at : SV_POSITION; half3 tint : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            Seen Vert(Point v)
            {
                Seen o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.at = TransformObjectToHClip(v.at.xyz);
                o.tint = v.tint.rgb;
                return o;
            }

            half4 Frag(Seen i) : SV_Target
            {
                return half4(i.tint, 1.0h);
            }
            ENDHLSL
        }
    }
}
