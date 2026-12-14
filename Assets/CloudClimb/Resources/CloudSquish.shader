Shader "SkyJump/CloudSquish"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _DentX ("Dent X", Range(0,1)) = 0.5
        _DentDepth ("Dent Depth", Range(-0.30,0.30)) = 0
        _DentWidth ("Dent Width", Range(0.05,1)) = 0.22
        _Squash ("Squash", Range(0.6,1.4)) = 1
        _HalfHeight ("Half Height", Float) = 0.375
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float _DentX;
            float _DentDepth;
            float _DentWidth;
            float _Squash;
            float _HalfHeight;

            v2f vert (appdata_t v)
            {
                v2f o;

                // 以云的底部为支点整体压扁/拉长，碰撞体不受影响。
                float s = _Squash;
                v.vertex.y = (v.vertex.y + _HalfHeight) * s - _HalfHeight;
                v.vertex.x *= 1.0 + (1.0 - s) * 0.35;

                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // 在踩踏位置做一条局部凹陷：把采样点上移，越靠近云顶位移越大，
                // 云顶轮廓因此被"压"出一个软坑，云底保持不动。
                float g = exp(-pow((i.texcoord.x - _DentX) / max(_DentWidth, 0.02), 2.0));
                float2 uv = i.texcoord;
                uv.y += _DentDepth * g * uv.y;

                fixed4 c = tex2D(_MainTex, uv) * i.color;
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
