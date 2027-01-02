// Takes one of the pictures of a far tree (Editor/World/FarTreeBaker.cs): colour and cover into the first target, facing and depth into the second. Never drawn in the game.
Shader "Hidden/OpenWorld/FarTreeBake"
{
    Properties { _BaseMap ("", 2D) = "white" {} _BaseColor ("", Color) = (1, 1, 1, 1) _Cutoff ("", Float) = 0 }
    SubShader
    {
        Cull Off ZWrite On ZTest LEqual
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _BaseMap; float4 _BaseMap_ST, _BaseColor; float _Cutoff; float4 _Middle, _AxisX, _AxisY, _AxisD, _Cell;          // _Middle.w: radius; _Cell: lower corner and size in the whole picture, 0 to 1
            struct Pixel { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; float3 normal : TEXCOORD1; float depth : TEXCOORD2; };
            Pixel Vert(appdata_base v)
            {
                Pixel o; float3 p = (v.vertex.xyz - _Middle.xyz) / _Middle.w; float2 at = _Cell.xy + (float2(dot(p, _AxisX.xyz), dot(p, _AxisY.xyz)) * 0.5 + 0.5) * _Cell.zw; o.depth = dot(p, _AxisD.xyz) * 0.5 + 0.5; at = at * 2 - 1;
                #if UNITY_UV_STARTS_AT_TOP
                at.y = -at.y;
                #endif
                #if UNITY_REVERSED_Z
                float z = o.depth;
                #else
                float z = 1 - o.depth * 2;
                #endif
                o.clip = float4(at, z, 1); o.uv = v.texcoord.xy * _BaseMap_ST.xy + _BaseMap_ST.zw; o.normal = v.normal; return o;
            }
            void Frag(Pixel i, out float4 colour : SV_Target0, out float4 facing : SV_Target1)
            {
                float4 c = tex2D(_BaseMap, i.uv); clip(c.a - _Cutoff); colour = float4(c.rgb * _BaseColor.rgb, 1); facing = float4(normalize(i.normal) * 0.5 + 0.5, i.depth);
            }
            ENDHLSL
        }
    }
}
