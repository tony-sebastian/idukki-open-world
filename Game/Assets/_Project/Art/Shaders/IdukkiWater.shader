// Rivers, streams and reservoirs, from above and from below.
// Above: what lies on the bed is seen through the water, bent by the ripples and dimmed by the depth; the sky is mirrored more the flatter one looks; fast and
// steep water breaks white; the ripples run with the current. Below: the round window overhead through which the world outside is seen (light bends into a cone of
// 48.6 degrees), and round it the underside of the surface as a mirror of the deep.
Shader "Idukki/Water"
{
    Properties
    {
        [Normal] _Ripples ("Ripples", 2D) = "bump" {}
        _RippleScale ("Metres per tile", Float) = 6
        _RippleStrength ("Ripple strength", Range(0, 2)) = 0.55
        _Still ("Still water (a lake)", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Water" Tags { "LightMode" = "UniversalForward" } Cull Off ZWrite On Blend One Zero
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "IdukkiWater.hlsl"
            #include "IdukkiMirror.hlsl"
            TEXTURE2D(_Ripples); SAMPLER(sampler_Ripples); TEXTURE2D(_WaterMirror); SAMPLER(sampler_WaterMirror); TEXTURE2D(_IdukkiRings); SAMPLER(sampler_IdukkiRings); float4 _IdukkiRingsAt; float4 _WaterMirrorHow; float _WaterTooFar;          // the world seen from below (Rendering/WaterMirror): how strong, at what height
            CBUFFER_START(UnityPerMaterial) float4 _Ripples_ST; float _RippleScale, _RippleStrength, _Still; CBUFFER_END

            struct Attributes { float4 position : POSITION; half4 colour : COLOR; float2 uv : TEXCOORD0; float2 flow : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 clip : SV_POSITION; float3 world : TEXCOORD0; half4 colour : COLOR; float4 screen : TEXCOORD1; float3 flowFog : TEXCOORD2; float2 along : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vert(Attributes v)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); VertexPositionInputs p = GetVertexPositionInputs(v.position.xyz);
                o.clip = p.positionCS; o.world = p.positionWS; o.colour = v.colour; o.along = v.uv; o.screen = ComputeScreenPos(p.positionCS); o.flowFog = float3(v.flow, ComputeFogFactor(p.positionCS.z)); return o;
            }

            half2 Slope(float2 p) { half3 n = UnpackNormal(SAMPLE_TEXTURE2D(_Ripples, sampler_Ripples, p)); return n.xy; }

            // Ripples carried by the current. A pattern dragged for ever would smear, so two copies take turns, each dragged for a second or two and faded out.
            half2 Ripples(float2 p, float2 flow, float time, out half foam)
            {
                const float Turn = 1.7; float a = frac(time / Turn), b = frac(time / Turn + 0.5); half fade = abs(a * 2 - 1); float2 pa = p - flow * (a - 0.5) * Turn, pb = p - flow * (b - 0.5) * Turn + 3.17; float s = 1 / _RippleScale;
                half2 n = lerp(Slope(pa * s) + Slope(pa * s * 2.9 + 0.3) * 0.7, Slope(pb * s) + Slope(pb * s * 2.9 + 0.3) * 0.7, fade);
                n += Slope(p * s * 0.31 + time * 0.011) * 0.5 + Slope(p.yx * s * 1.3 - time * 0.023) * 0.4;                       // the wind's own ripples
                n *= 0.45 + 1.0 * SAMPLE_TEXTURE2D(_WaterPatterns, sampler_WaterPatterns, p * 0.021 - flow * time * 0.004).b; foam = lerp(SAMPLE_TEXTURE2D(_WaterPatterns, sampler_WaterPatterns, pa * 0.21).g, SAMPLE_TEXTURE2D(_WaterPatterns, sampler_WaterPatterns, pb * 0.21).g, fade); return n;
            }

            // Rings from steps, swimmers and wheels (Rendering/WaterRings): which way the water leans with them.
            half2 RingSlope(float2 p)
            {
                float2 uv = (p - _IdukkiRingsAt.xy) * _IdukkiRingsAt.z; if (_IdukkiRingsAt.z <= 0 || any(abs(uv - 0.5) > 0.49)) return 0; float e = _IdukkiRingsAt.z * _IdukkiRingsAt.w;
                #define HEIGHT(x, y) SAMPLE_TEXTURE2D_LOD(_IdukkiRings, sampler_IdukkiRings, uv + float2(x, y), 0).r
                return -half2(HEIGHT(e, 0) - HEIGHT(-e, 0), HEIGHT(0, e) - HEIGHT(0, -e)) / (2 * _IdukkiRingsAt.w);
            }
            // Foam drawn out into threads along the river, where it runs fast. along: metres from the middle, and metres down the river, so that the threads follow its bends.
            half Threads(float2 along, float speed, float time)
            {
                half fast = smoothstep(0.7, 1.9, speed) * (1 - _Still); if (fast < 0.01) return 0; const float Turn = 2.3; float a = frac(time / Turn), b = frac(time / Turn + 0.5);
                float2 uv = along * float2(0.37, 0.042), run = float2(0, speed * Turn * 0.042); half f = lerp(SAMPLE_TEXTURE2D(_WaterPatterns, sampler_WaterPatterns, uv - run * (a - 0.5)).g, SAMPLE_TEXTURE2D(_WaterPatterns, sampler_WaterPatterns, uv - run * (b - 0.5) + 0.43).g, abs(a * 2 - 1));
                return saturate((f - (1 - 0.38 * fast)) * 3.5) * fast;
            }

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                float time = _Time.y; float speed = length(i.flowFog.xy); half broken; half2 slope = Ripples(i.world.xz, i.flowFog.xy, time, broken) * _RippleStrength * (0.35 + 0.35 * min(speed, 2.5) + _Still * 0.12);
                float3 toEye = GetCameraPositionWS() - i.world; float distance = length(toEye); float3 view = toEye / distance; slope *= saturate(1.15 - distance / 420); slope += clamp(RingSlope(i.world.xz) * 1.8, -0.45, 0.45);        // far ripples are finer than a pixel
                float2 uv = i.screen.xy / i.screen.w; Light sun = GetMainLight(TransformWorldToShadowCoord(i.world)); half shade = sun.shadowAttenuation; half3 sky = SampleSH(half3(0, 1, 0)); half3 lit = sun.color * shade * saturate(sun.direction.y) + sky;

                if (!front && _WorldSpaceCameraPos.y < i.world.y - 0.002 && view.y < 0)         // its underside is seen; the rapid above him, higher than his eyes, is not (P-0094)
                {
                    float3 up = -view, n = normalize(float3(slope.x * 1.5, 1, slope.y * 1.5)); float cosine = saturate(dot(up, n)), sine2 = 1.77 * (1 - cosine * cosine);      // refractive index 1.33, squared
                    half outside = 1 - smoothstep(0.86, 1.0, sine2); float bent = sqrt(saturate(1 - sine2)); half back = 0.02 + 0.98 * pow(1 - bent, 5);
                    float2 lens = uv + n.xz * 0.10 * saturate(2 / (1 + distance * 0.1)); half3 above = SampleSceneColor(lens);
                    half3 mirror = WaterGlows * 1.7 * lit * (1.1 + 1.6 * saturate(slope.x + slope.y)) ; half rim = smoothstep(0.55, 0.93, sine2) * outside;
                    half3 c = lerp(mirror, above * (1 - back) + mirror * back, outside) + rim * lit * 0.10; c += pow(saturate(dot(up, normalize(sun.direction + n * 0.35))), 60) * sun.color * outside * 0.9; return half4(c, 1);
                }

                // Through the water: how much of it lies between the surface and what is under it, along the line of sight.
                float here = i.screen.w; float2 bend = slope * 0.026 * saturate(4 / distance + 0.15); float under = LinearEyeDepth(SampleSceneDepth(uv + bend), _ZBufferParams); if (under < here) { bend = 0; under = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams); }
                if (_WaterTooFar > 0.5) under = here + 4;          // a phone has no picture of what lies behind far water: deep water is shown
                float path = max(0, under - here) * distance / max(here, 0.01), depth = path * max(view.y, 0.05); half3 bed = SampleSceneColor(uv + bend);
                float3 bedAt = i.world - view * path; bed *= 1 + LightNet(bedAt.xz + sun.direction.xz * depth, time) * exp(-depth * 0.35) * saturate(depth * 3) * shade * 0.75;
                half3 left = WaterLeft(path * 0.8), body = WaterGlows * lit * (1.6 + 0.35 * min(speed, 3)); half3 through = bed * left + body * (1 - left);

                float3 n = normalize(float3(slope.x, 1, slope.y)); half facing = saturate(dot(n, view)), mirrored = 0.02 + 0.98 * pow(1 - facing, 5); float3 way = reflect(-view, n); way.y = max(way.y, 0.04);
                half3 sheen = GlossyEnvironmentReflection(way, lerp(0.16, 0.34, saturate(distance / 60)), 1); // Near him the water mirrors what really stands there: hills, trees, bridges, himself. The ripples pull the picture about, more up and down than sideways.
                float2 seen = float2(uv.x + slope.x * 0.10, 1 - uv.y - slope.y * 0.16); half true_ = _WaterMirrorHow.x * (1 - smoothstep(0.5, 1.6, abs(i.world.y - _WaterMirrorHow.y))); if (true_ > 0.001) sheen = lerp(sheen, SAMPLE_TEXTURE2D_LOD(_WaterMirror, sampler_WaterMirror, seen, 0).rgb, true_);
                if (_WaterTooFar < 0.5 && true_ < 0.99 && mirrored > 0.05) { half4 met = MirroredFromThePicture(i.world, way, i.clip.xy); sheen = lerp(sheen, met.rgb, met.a * (1 - true_)); }          // brooks, small ponds, and rivers on the lower levels
                sheen = min(sheen, 6);          // nothing mirrored is so bright that its glow covers the river (P-0136)
                half3 c = lerp(through, sheen, mirrored * 0.92);
                half3 h = SafeNormalize(sun.direction + view); c += sun.color * shade * pow(saturate(dot(n, h)), 420) * 5 * saturate(sun.direction.y * 4);

                // White water: where it drops, where it runs fast, and a thin broken line where it laps the bank.
                half rough = saturate(i.colour.g * 1.25) * (1 - _Still), lap = (1 - smoothstep(0.02, 0.16, depth)) * 0.5 * saturate(speed + 0.25); half white = max(saturate((broken - (1 - max(rough, lap))) * 3.2), Threads(i.along, speed, time) * 0.7); c = lerp(c, lit * 0.62, white * 0.85);
                c = lerp(bed, c, saturate(depth * 14)); c = MixFog(c, i.flowFog.z); return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
