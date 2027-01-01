// The view from above, put together of two pictures: what the eye he plays with has drawn, and everything there is. Inside his view what is drawn keeps its colours; what is not drawn is
// dark grey; what is drawn though he does not look there is red. The ground itself is left out of the first picture (the engine does not let another eye's view decide about it; for his own
// eye it does leave out what lies behind him: 66,000 triangles, 4,300 looking up): within his view it is shown paler, outside grey. Background of the first picture is pure magenta, which nothing in the world is. Runtime/DevTools/Top/TopEye.cs.
Shader "Hidden/Idukki/TopView"
{
    Properties { _Drawn ("Drawn for his eye", 2D) = "black" {} _All ("All there is", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _Drawn, _All; float4 _AllAt, _Sight; // _AllAt: scale and shift of the second picture, which is older; _Sight: which way he looks, and the cosine of half his view
            struct Point { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };
            Point Vert(float4 at : POSITION, float2 uv : TEXCOORD0) { Point o; o.clip = UnityObjectToClipPos(at); o.uv = uv; return o; }
            half4 Frag(Point i) : SV_Target
            {
                half3 drawn = tex2D(_Drawn, i.uv).rgb, all = tex2D(_All, i.uv * _AllAt.x + _AllAt.yz).rgb; half grey = dot(all, half3(0.3, 0.59, 0.11));
                float2 way = i.uv - 0.5; float far = length(way); bool seen = far < 0.012 || dot(way, _Sight.xy) >= _Sight.z * far;
                if (distance(drawn, half3(1, 0, 1)) < 0.05) return half4(seen ? lerp(all, grey.xxx, 0.45) * 0.7 : grey * 0.30 + half3(0.02, 0.03, 0.05), 1);
                return half4(seen ? drawn : lerp(drawn, half3(1, 0.05, 0.02), 0.62), 1);
            }
            ENDHLSL
        }
    }
}
