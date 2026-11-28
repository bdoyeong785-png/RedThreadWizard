Shader "Custom/ChromaKey"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _KeyColor ("Chroma Key Color", Color) = (0, 1, 0, 1)
        _Threshold ("Threshold (제거 범위)", Range(0, 1)) = 0.45
        _Smooth ("Smoothness (경계 부드러움)", Range(0, 0.5)) = 0.1
        _Color ("Tint Color", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float2 uv : TEXCOORD0; float4 vertex : POSITION; };

            sampler2D _MainTex;
            fixed4 _Color;
            float4 _KeyColor;
            float _Threshold;
            float _Smooth;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv);
                // 1. 원본 초록색 기준으로 배경 완전 투명화
                float diff = distance(col.rgb, _KeyColor.rgb);
                float alpha = smoothstep(_Threshold, _Threshold + _Smooth, diff);
                
                // 2. 투명해진 픽셀은 색도 아예 0으로 날려버려 네모 잔상 방지
                fixed3 finalRgb = col.rgb * _Color.rgb;
                return fixed4(finalRgb, col.a * alpha * _Color.a);
            }
            ENDCG
        }
    }
}