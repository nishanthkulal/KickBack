Shader "UI/KickbackIrisWipe"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Iris Color", Color) = (0.118, 0.141, 0.188, 1)
        _Center ("Center UV", Vector) = (0.5, 0.5, 0, 0)
        _Radius ("Radius", Float) = 1.5
        _Aspect ("Aspect", Float) = 1.7777
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off Lighting Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t { float4 vertex : POSITION; float2 texcoord : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };

            fixed4 _Color;
            float4 _Center;
            float _Radius;
            float _Aspect;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.uv = IN.texcoord;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float2 delta = IN.uv - _Center.xy;
                delta.x *= _Aspect;
                float dist = length(delta);
                float edge = smoothstep(_Radius - 0.01, _Radius + 0.01, dist);
                return fixed4(_Color.rgb, _Color.a * edge);
            }
            ENDCG
        }
    }
}
