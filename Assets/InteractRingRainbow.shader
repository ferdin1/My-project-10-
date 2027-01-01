Shader "UI/Interact Ring Rainbow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)

        [Header(Rainbow Palette)]
        _ColorA ("Color A", Color) = (1, 0.02, 0.12, 1)
        _ColorB ("Color B", Color) = (1, 0.25, 0.02, 1)
        _ColorC ("Color C", Color) = (1, 0.9, 0.02, 1)
        _ColorD ("Color D", Color) = (0.08, 1, 0.18, 1)
        _ColorE ("Color E", Color) = (0.02, 0.4, 1, 1)
        _ColorF ("Color F", Color) = (0.85, 0.02, 1, 1)

        [Header(Motion and Effects)]
        _RainbowCycles ("Rainbow Cycles", Range(0.5, 8)) = 1
        _Speed ("Rotation Speed", Range(-4, 4)) = 0.45
        _Glow ("Glow", Range(0, 2)) = 0.4
        _PulseSpeed ("Pulse Speed", Range(0, 12)) = 3.2
        _PulseAmount ("Pulse Amount", Range(0, 1)) = 0.15
        _SparkleAmount ("Sparkle Amount", Range(0, 2)) = 0.35
        _SparkleCount ("Sparkle Count", Range(2, 40)) = 18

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
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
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
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _ColorA;
            fixed4 _ColorB;
            fixed4 _ColorC;
            fixed4 _ColorD;
            fixed4 _ColorE;
            fixed4 _ColorF;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float _RainbowCycles;
            float _Speed;
            float _Glow;
            float _PulseSpeed;
            float _PulseAmount;
            float _SparkleAmount;
            float _SparkleCount;

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(o.worldPosition);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            float3 RainbowPalette(float value)
            {
                float position = frac(value) * 6.0;
                float segment = floor(position);
                float blend = frac(position);

                if (segment < 1.0) return lerp(_ColorA.rgb, _ColorB.rgb, blend);
                if (segment < 2.0) return lerp(_ColorB.rgb, _ColorC.rgb, blend);
                if (segment < 3.0) return lerp(_ColorC.rgb, _ColorD.rgb, blend);
                if (segment < 4.0) return lerp(_ColorD.rgb, _ColorE.rgb, blend);
                if (segment < 5.0) return lerp(_ColorE.rgb, _ColorF.rgb, blend);
                return lerp(_ColorF.rgb, _ColorA.rgb, blend);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 color = (tex2D(_MainTex, i.texcoord) + _TextureSampleAdd) * i.color;

                float2 centeredUv = i.texcoord - 0.5;
                float angle = atan2(centeredUv.y, centeredUv.x) * 0.15915494 + 0.5;
                float movingAngle = angle + _Time.y * _Speed;
                float3 rainbow = RainbowPalette(movingAngle * _RainbowCycles);

                float pulse = sin(_Time.y * _PulseSpeed + angle * 6.2831853) * _PulseAmount;
                float sparkleWave = sin(movingAngle * 6.2831853 * _SparkleCount);
                float sparkle = pow(saturate(sparkleWave * 0.5 + 0.5), 12.0) * _SparkleAmount;
                float brightness = max(0.0, 1.0 + _Glow + pulse + sparkle);

                color.rgb *= rainbow * brightness;

                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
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