// Vien sang om vu khi +17...+20 va vet sang chay doc vu khi (docs/app/character-sprites.md#vu-khi-17-20).
// _MainTex la anh "do gan" wfx_*_near.png: 255 o than vu khi, giam 5 moi diem anh tam.
// look.w = 0: vien va quang (duoi nguoi); look.w = 1: vet sang (tren vu khi), look = (cho tren vu khi 0...1, cho vet sang, be rong, 1).
// Phan stencil/clip la cua UI/Default.
Shader "Games/UI Weapon Rim"
{
    Properties
    {
        [PerRendererData] _MainTex ("Near page", 2D) = "black" {}
        _RimColor ("Rim", Color) = (1, 0.9, 0.55, 1)
        _WideColor ("Wide", Color) = (1, 0.4, 0.1, 1)
        _BandColor ("Band", Color) = (1, 0.95, 0.78, 1)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT

            struct appdata_t
            {
                float4 vertex    : POSITION;
                float4 color     : COLOR;
                float4 texcoord  : TEXCOORD0;
                float4 texcoord1 : TEXCOORD1;
            };

            struct v2f
            {
                float4 vertex        : SV_POSITION;
                fixed4 color         : COLOR;
                float4 uv            : TEXCOORD0;
                float4 look          : TEXCOORD1;
                float4 worldPosition : TEXCOORD2;
            };

            float4 _ClipRect;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                o.look = v.texcoord1;
                o.color = v.color;
                return o;
            }

            float clip2D(float4 world)
            {
                #ifdef UNITY_UI_CLIP_RECT
                return UnityGet2DClipping(world.xy, _ClipRect);
                #else
                return 1;
                #endif
            }

            sampler2D _MainTex;
            half4 _RimColor, _WideColor, _BandColor;

            fixed4 frag(v2f i) : SV_Target
            {
                float near = tex2D(_MainTex, i.uv.xy).r;
                float away = (1 - near) * 51;
                float show = i.color.a * clip2D(i.worldPosition);
                if (i.look.w > 0.5)
                {
                    float at = (i.look.x - i.look.y) / i.look.z;
                    float band = smoothstep(0.965, 0.995, near) * exp(-at * at) * _BandColor.a;
                    return fixed4(_BandColor.rgb * band * show, 0);
                }
                float wide = smoothstep(17, 1, away) * _WideColor.a;
                float rim = smoothstep(5, 1, away) * _RimColor.a;
                half3 c = _WideColor.rgb * wide * (1 - rim) + _RimColor.rgb * rim;
                return fixed4(c, wide + rim - wide * rim) * show;
            }
            ENDCG
        }
    }
}
