Shader "UI/RoundedRectTextureNormalized"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Radius ("Corner Radius", Range(0,0.5)) = 0.25
        _Smoothness ("Edge Smoothness", Range(0.001,0.5)) = 0.02
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _Radius;
            float _Smoothness;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // sample texture
                fixed4 texCol = tex2D(_MainTex, i.uv) * _Color;

                // map to -1..1 space
                float2 uv = i.uv * 2.0 - 1.0;

                // compute rounded rect distance
                float2 absUV = abs(uv);
                float2 corner = 1.0 - _Radius;  // keeps full size
                float2 d = absUV - corner;

                float dist = length(max(d,0.0)) + min(max(d.x,d.y),0.0);

                // smooth alpha edges
                float alpha = smoothstep(0.0, _Smoothness, -dist);

                texCol.a *= alpha;
                return texCol;
            }
            ENDCG
        }
    }
}
