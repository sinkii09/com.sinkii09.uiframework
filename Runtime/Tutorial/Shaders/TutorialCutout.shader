// Tutorial dim with a rounded-rect hole and a pulse ring around it (TutorialCutoutGraphic).
// Per vertex (set by the graphic, so no material change per step):
//   TEXCOORD0.xy = local position (px)   TEXCOORD1 = hole centre.xy + half size.zw (px; zero size = no hole)
//   TEXCOORD2.x = dim alpha 0..1         TEXCOORD2.y = ring alpha 0..1   TEXCOORD2.z = ring offset (px)
// The canvas must enable the TexCoord1 and TexCoord2 shader channels (TutorialOverlayRoot does).
// Referenced through a material asset (TutorialCutout.mat via TutorialConfig) so builds never strip it.
Shader "UIFramework/UI/Tutorial Cutout"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _DimColor ("Dim Colour", Color) = (0, 0, 0, 0.72)
        _RingColor ("Pulse Ring Colour", Color) = (1, 0.86, 0.35, 1)
        _Radius ("Corner Radius (px)", Float) = 16
        _Feather ("Edge Feather (px)", Float) = 6
        _RingWidth ("Ring Width (px)", Float) = 4

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="False"
        }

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
        Blend One OneMinusSrcAlpha   // premultiplied, as UI/Default in Unity 6
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex    : POSITION;
                float4 color     : COLOR;
                float4 texcoord  : TEXCOORD0;
                float4 texcoord1 : TEXCOORD1;
                float4 texcoord2 : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            // All positional data in float: at mediump the SDF bands visibly on 1080+ px screens.
            struct v2f
            {
                float4 vertex        : SV_POSITION;
                half4  color         : COLOR;
                float2 local         : TEXCOORD0;
                float4 hole          : TEXCOORD1;
                float3 extra         : TEXCOORD2;
                float4 worldPosition : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            half4 _DimColor;
            half4 _RingColor;
            float _Radius;
            float _Feather;
            float _RingWidth;
            float4 _ClipRect;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.worldPosition = v.vertex;
                OUT.vertex = UnityObjectToClipPos(OUT.worldPosition);
                OUT.local = v.texcoord.xy;
                OUT.hole = v.texcoord1;
                OUT.extra = v.texcoord2.xyz;
                OUT.color = v.color;   // white; its alpha carries the CanvasGroup alpha
                return OUT;
            }

            // Signed distance to a rounded rect of half size h: negative inside.
            float RoundedRectDistance(float2 p, float2 h, float r)
            {
                r = min(r, min(h.x, h.y));
                float2 q = abs(p) - h + r;
                return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
            }

            half4 frag(v2f IN) : SV_Target
            {
                float hasHole = step(0.5, min(IN.hole.z, IN.hole.w));
                float d = RoundedRectDistance(IN.local - IN.hole.xy, max(IN.hole.zw, 0.001), _Radius);
                // No hole: treat every pixel as far outside.
                d = lerp(100000.0, d, hasHole);

                float outside = smoothstep(0.0, max(_Feather, 0.001), d);
                float dimA = _DimColor.a * IN.extra.x * outside;

                // Ring band from d = offset to d = offset + width, softened by one pixel on each side.
                float band = abs(d - IN.extra.z - _RingWidth * 0.5) - _RingWidth * 0.5;
                float ringA = _RingColor.a * IN.extra.y * hasHole * (1.0 - smoothstep(0.0, 1.0, band));

                // Ring over dim, premultiplied.
                float a = ringA + dimA * (1.0 - ringA);
                float3 rgb = _RingColor.rgb * ringA + _DimColor.rgb * dimA * (1.0 - ringA);
                half4 color = half4(rgb, a) * IN.color.a;

                #ifdef UNITY_UI_CLIP_RECT
                color *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif

                return color;
            }
        ENDCG
        }
    }
}
