// One step of the rings on the water (Rendering/WaterRings; the numbers are Rules/Water/RingField). In red how high each square stands, in green how high it stood the step before.
Shader "Hidden/OpenWorld/Rings"
{
    Properties { _MainTex ("Heights", 2D) = "black" {} }
    SubShader
    {
        Pass
        {
            Cull Off ZTest Always ZWrite Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); float4 _RingNumbers, _RingShift, _RingStirs[8];      // pull, share of speed kept, share of height kept, one square; stirs: where, how wide, how deep
            struct Varyings { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(float2 uv : TEXCOORD0)
            {
                Varyings o; o.uv = uv; o.clip = float4(uv * 2 - 1, 0.5, 1);
                #if UNITY_UV_STARTS_AT_TOP
                o.clip.y = -o.clip.y;
                #endif
                return o;
            }
            float2 At(float2 uv) { return any(abs(uv - 0.5) > 0.5) ? 0 : SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0).rg; }
            float4 Frag(Varyings i) : SV_Target
            {
                float2 from = i.uv + _RingShift.xy; float e = _RingNumbers.w; float2 here = At(from); float around = At(from + float2(e, 0)).r + At(from - float2(e, 0)).r + At(from + float2(0, e)).r + At(from - float2(0, e)).r;
                float next = (here.r + (here.r - here.g) * _RingNumbers.y + _RingNumbers.x * (around - 4 * here.r)) * _RingNumbers.z;
                UNITY_LOOP for (int k = 0; k < 8; k++) { float2 d = (i.uv - _RingStirs[k].xy) / _RingStirs[k].z; float r = 3 * dot(d, d), here_ = exp(-r); next = lerp(next, -_RingStirs[k].w * (1 - r) * here_, here_ * _RingShift.z); }      // pressed TO a depth, and what is pushed away stands round it: a man treading water digs no pit (P-0093)
                float2 rim = abs(i.uv - 0.5); float soft = smoothstep(0.5, 0.44, max(rim.x, rim.y)); return float4(clamp(next, -0.4, 0.4) * soft, here.r * soft, 0, 1);      // rings run out at the rim instead of coming back from it
            }
            ENDHLSL
        }
    }
}
