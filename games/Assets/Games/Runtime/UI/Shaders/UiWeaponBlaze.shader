// Lua, tia set, dom sang cua vu khi +17...+20 cho uGUI, khong dung anh (docs/app/character-sprites.md#vu-khi-17-20).
// uv = (ngang -1...1, doc -1...1, do nong o giua, phan loi trang 0...1); look = (nguong, do mem, cong sang 0...1).
// Nhieu luoi lua ve theo tung muc nong (moi muc mot nguong) nen cho cac luoi de len nhau lien mot khoi.
// Phan stencil/clip la cua UI/Default.
Shader "Games/UI Weapon Blaze"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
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

            fixed4 frag(v2f i) : SV_Target
            {
                float r = length(i.uv.xy);
                float heat = saturate(1 - r) * i.uv.z;
                float a = smoothstep(i.look.x - i.look.y, i.look.x + i.look.y, heat) * i.color.a * clip2D(i.worldPosition);
                half3 c = i.color.rgb;
                float core = i.uv.w, ring = core + (1 - core) * 0.42;
                float lit = step(0.001, core);
                c = lerp(c, lerp(c, 1, 0.62), lit * smoothstep(ring + 0.14, ring - 0.14, r));
                c = lerp(c, 1, lit * smoothstep(core + 0.14, core - 0.14, r));
                return fixed4(c * a, a * (1 - i.look.z));
            }
            ENDCG
        }
    }
}
