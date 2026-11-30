// Hieu ung vu khi cho uGUI, theo assets/shaders/wfx.frag cua game 1.1.2 (docs/app/character-sprites.md#hieu-ung-vu-khi).
// Lop lua/set/bang: anh RGB nen den, blend ONE/ONE, chi giu trong tam "reach" quanh hinh vu khi cua khung dang ve:
//   keep = trong_khung_near * clamp((near.a*255 - edge + 15) / 30, 0, 1); mau ra = (rgb * keep * a, 0).
// UV1 (TEXCOORD1) la toa do tren anh "do gan" (wfx_*_near.png), C# tinh cho tung dinh nhu u_worldToNear cua game.
// Phan stencil/clip la cua UI/Default.
Shader "Games/UI Weapon Fx"
{
    Properties
    {
        [PerRendererData] _MainTex ("Element page", 2D) = "black" {}
        _NearTex ("Near", 2D) = "black" {}
        _NearRect ("Near rect (u0, v0, u1, v1)", Vector) = (0,0,1,1)
        _Edge ("Edge", Float) = 255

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
        Blend One One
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
                float2 texcoord  : TEXCOORD0;
                float2 texcoord1 : TEXCOORD1;
            };

            struct v2f
            {
                float4 vertex        : SV_POSITION;
                fixed4 color         : COLOR;
                float2 texcoord      : TEXCOORD0;
                float2 nearUV        : TEXCOORD1;
                float4 worldPosition : TEXCOORD2;
            };

            sampler2D _MainTex;
            sampler2D _NearTex;
            float4 _NearRect;
            float _Edge;
            float4 _ClipRect;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.nearUV = v.texcoord1;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                half3 c = tex2D(_MainTex, i.texcoord).rgb;
                float inside = step(_NearRect.x, i.nearUV.x) * step(i.nearUV.x, _NearRect.z)
                             * step(_NearRect.y, i.nearUV.y) * step(i.nearUV.y, _NearRect.w);
                // Anh "do gan" la anh xam (wfx_*_near.png): kenh r giu gia tri, nhu kenh a cua Pixmap trong game.
                float n = tex2D(_NearTex, i.nearUV).r * 255.0;
                float keep = inside * saturate((n - _Edge + 15.0) / 30.0);
                #ifdef UNITY_UI_CLIP_RECT
                keep *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                return fixed4(c * keep * i.color.a, 0);
            }
            ENDCG
        }
    }
}
