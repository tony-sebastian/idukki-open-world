// The photographed sky, the sky of every other hour painted from its clouds (World/Daylight says where the sun stands and what colours there are), and in front of it the cloud that bad weather brings: a grey ceiling with slow, heavy shapes in it that closes as _Cloud goes from 0 to 1. At 0 it is the photograph alone.
Shader "OpenWorld/Sky"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Sky photograph (latitude and longitude)", 2D) = "grey" {}
        _Exposure ("Exposure", Range(0, 4)) = 1
        _PhotoSun ("Way to the sun in the photograph", Vector) = (0, 1, 0, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); float _Exposure; float4 _PhotoSun; float4 _SkySun, _SkyMoon, _SkyDay, _SkyZenith, _SkyLow, _SkyGlow, _SkyLight; float4 _SkyWeather;         // x: how closed the cloud is, y: how dark, z: lightning, w: time the clouds have drifted
            struct Varyings { float4 clip : SV_POSITION; float3 dir : TEXCOORD0; };
            Varyings Vert(float4 position : POSITION) { Varyings o; o.clip = TransformObjectToHClip(position.xyz); o.dir = position.xyz; return o; }
            float Hash(float2 p) { p = frac(p * float2(123.34, 345.45)); p += dot(p, p + 34.345); return frac(p.x * p.y); }
            float Noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y); }
            float Heap(float2 p) { float s = 0, a = 0.5; for (int k = 0; k < 5; k++) { s += a * Noise(p); p = mul(float2x2(1.6, 1.2, -1.2, 1.6), p) + 17.3; a *= 0.5; } return s; }
            float Hash3(float3 p) { p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return frac((p.x + p.y) * p.z); }
            float3 Turned(float3 d, float a) { float s, c; sincos(a, s, c); return float3(d.x * c - d.z * s, d.y, d.x * s + d.z * c); }
            // Stars: one in some of the cells of a fine grid round the eye, few bright and many faint, slowly going round.
            float Stars(float3 d) { float3 p = d * 95, cell = floor(p - 0.5); float sum = 0; UNITY_LOOP for (int k = 0; k < 8; k++) { float3 o = cell + float3(k & 1, (k >> 1) & 1, k >> 2), at = o + 0.5 + (float3(Hash3(o), Hash3(o + 7.1), Hash3(o + 13.7)) - 0.5) * 0.7; float h = Hash3(o + 31.4); if (h < 0.86) continue; float bright = pow((h - 0.86) * 7.14, 9) * 2.6 + 0.035 + 0.10 * (h - 0.86) * 7.14; float3 way = normalize(at); float far = length(cross(way, d)) * 95; sum += bright * smoothstep(0.105, 0.015, far) * step(0, dot(way, d)); } return sum; }
            half3 Hours(float3 d, half3 photo)
            {
                float3 sun = _SkySun.xyz, moon = _SkyMoon.xyz; float up = saturate(d.y); half bright = dot(photo, half3(0.2126, 0.7152, 0.0722)); half near = smoothstep(0.945, 0.985, dot(Turned(d, -_SkyDay.w), _PhotoSun.xyz));
                // Cloud is what is not blue. Round the photograph's own sun the picture is burnt out: there it is taken as thin cloud of even light.
                half cloud = saturate((photo.r / max(photo.b, 0.001) - 0.36) / 0.42) * smoothstep(-0.02, 0.10, d.y); cloud = lerp(cloud, cloud * 0.35, near); bright = lerp(bright, 0.55, near);
                float low = pow(1 - up, 3.2); half3 clear = lerp(_SkyZenith.rgb, _SkyLow.rgb, low); float2 flat = normalize(d.xz + 1e-5), side = normalize(sun.xz + 1e-5); float towards = saturate(dot(flat, side) * 0.5 + 0.5), closeTo = saturate(dot(d, sun));
                half3 glow = _SkyGlow.rgb * (pow(towards, 5) * pow(1 - up, 5) * 0.75 + pow(closeTo, 9) * 0.35 + pow(closeTo, 60) * 0.5); clear += glow;
                half3 shade = lerp(_SkyLow.rgb, _SkyZenith.rgb, 0.45) * 0.85 + glow * 0.35; half lit = saturate(bright * 1.1); half3 heap = shade * (0.45 + 0.55 * lit) + _SkyLight.rgb * lit * lit * (0.30 + 0.55 * pow(towards, 2) + 0.5 * pow(closeTo, 6)); half3 c = lerp(clear, heap, cloud * 0.92);
                float open = 1 - cloud * 0.92; float night = _SkyDay.z; if (night > 0.001 && d.y > 0) { float air = smoothstep(0.02, 0.30, d.y); float3 s = Turned(d, _SkyDay.w * 4); float band = exp(-pow(dot(s, normalize(float3(0.55, 0.45, -0.70))) * 4.2, 2)); c += (Stars(s) * half3(0.95, 0.97, 1.05) + band * (0.006 + 0.022 * pow(Heap(s.xz * 5 + s.y * 3), 2)) * half3(0.85, 0.90, 1.1)) * (night * open * air); }
                return c;
            }
            float2 Place(float3 of) { return float2(0.5 - atan2(of.z, of.x) * 0.15915494, 1 - acos(clamp(of.y, -1, 1)) * 0.31830989); }
            // What the photograph would show where its own sun has burnt it out: the sky that stands round that place, from four sides, each the more the nearer.
            // Painted blue there instead was a dark patch in a bright sky (P-0135).
            half3 RoundItsSun(float3 of)
            {
                float3 sun = _PhotoSun.xyz, x = normalize(cross(sun, float3(0.12, 0.05, 1))), y = cross(x, sun); float2 at = float2(dot(of, x), dot(of, y)) * 2.6; half4 sum = 0;
                UNITY_LOOP for (int k = 0; k < 4; k++) { float2 to = k < 2 ? float2(1 - 2 * k, 0) : float2(0, 5 - 2 * k); half share = 0.25 + 0.75 * pow(saturate(0.5 + 0.5 * dot(to, at)), 2); sum += half4(SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, Place(normalize(sun * 2.6 + x * to.x + y * to.y)), 6).rgb, 1) * share; }
                return sum.rgb / sum.a;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir), of = _SkySun.w > 0.5 ? Turned(d, -_SkyDay.w) : d; float2 uv = float2(0.5 - atan2(of.z, of.x) * 0.15915494, 1 - acos(clamp(d.y, -1, 1)) * 0.31830989);
                // The seam where the longitude jumps would pick the smallest mip: the size of a step is taken from the direction instead.
                half3 sky = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0).rgb * 0.983 * _Exposure;
                if (_SkySun.w > 0.5)
                {
                    half near = smoothstep(0.945, 0.985, dot(of, _PhotoSun.xyz)); half3 hours = Hours(d, sky); half cloud = saturate((sky.r / max(sky.b, 0.001) - 0.36) / 0.42) * (1 - near * 0.65); if (near > 0.001) sky = lerp(sky, RoundItsSun(of) * 0.983 * _Exposure, near); sky = lerp(hours, sky, _SkyDay.x);
                    // The sun's own disc, and the moon's with its grey seas.
                    float s = dot(d, _SkySun.xyz), rise = smoothstep(-0.03, 0.0, d.y); half thin = 1 - cloud * 0.86; sky += _SkyLight.rgb * (smoothstep(0.99993, 0.99997, s) * 16 + pow(saturate(s), 1400) * 1.6) * thin * rise * smoothstep(-0.04, 0.0, _SkySun.y);
                    float m = dot(d, _SkyMoon.xyz); if (m > 0.9 && _SkyMoon.w > 0.001) { float3 x = normalize(cross(_SkyMoon.xyz, float3(0, 1, 0.01))), y = cross(x, _SkyMoon.xyz); float2 at = float2(dot(d, x), dot(d, y)) / 0.0165; float face = smoothstep(1.03, 0.97, length(at)), seas = smoothstep(0.35, 0.70, Heap(at * 1.7 + 4.3)); sky = lerp(sky, half3(0.95, 0.96, 0.92) * lerp(2.2, 1.15, seas), face * _SkyMoon.w * thin * rise); sky += half3(0.55, 0.68, 1.0) * (pow(saturate(m), 900) * 0.10 + pow(saturate(m), 60) * 0.018) * _SkyMoon.w * rise; }
                }
                // The air of the hills is damp: the blue over him is paler than over a desert, where such photographs are often taken, and paler still lower down.
                half pale = dot(sky, half3(0.2126, 0.7152, 0.0722)); sky = lerp(pale.xxx, sky, 0.76) * half3(1.00, 1.05, 1.02) + half3(0.030, 0.045, 0.055) * (_SkySun.w > 0.5 ? saturate(_SkyDay.y) : 1) * (0.5 + 0.8 * pow(1 - saturate(d.y), 2));
                float shut = _SkyWeather.x;
                if (shut > 0.004)
                {
                    float up = max(d.y, 0) + 0.10; float2 at = d.xz / up; float heap = Heap(at * 0.9 + _SkyWeather.w * float2(0.012, 0.007)); float fine = Heap(at * 2.7 - _SkyWeather.w * float2(0.009, 0.013));
                    float thick = saturate(heap * 0.75 + fine * 0.35); half3 grey = lerp(half3(0.74, 0.79, 0.83), half3(0.33, 0.37, 0.41), smoothstep(0.35, 0.72, thick)); half3 low = half3(0.70, 0.74, 0.76); grey = lerp(low, grey, smoothstep(0.02, 0.32, d.y));
                    grey *= lerp(1.0, 0.42, _SkyWeather.y) * (_SkySun.w > 0.5 ? max(_SkyDay.y, 0.018) : 1); if (_SkySun.w > 0.5) grey = lerp(grey, grey * half3(1.15, 0.92, 0.80), saturate(_SkyGlow.r)); grey += _SkyWeather.z * half3(0.75, 0.80, 1.0) * (0.35 + 0.9 * (1 - thick));
                    // It closes from the thickest places outwards.
                    float cover = smoothstep(1.02 - shut * 1.25, 1.02 - shut * 1.25 + 0.30, thick); cover = lerp(cover, 1, smoothstep(0.55, 0.95, shut)); sky = lerp(sky, grey, cover);
                }
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
}
