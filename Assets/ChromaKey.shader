Shader "Custom/ChromaKey"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _KeyColor ("Chroma Key Color", Color) = (0, 1, 0, 1)
        _Threshold ("Threshold", Range(0, 1)) = 0.55
        _Smooth ("Smoothness", Range(0, 0.5)) = 0.02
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
                float diff = distance(col.rgb, _KeyColor.rgb);
                if (diff < _Threshold) discard; // 초록 배경을 아예 그려버리지 않고 삭제

                float alpha = smoothstep(_Threshold, _Threshold + _Smooth, diff);
                return fixed4(col.rgb * _Color.rgb, col.a * alpha * _Color.a);
            }
            ENDCG
        }
    }
}