// SketchToColor.shader (Assets/Shaders): material for the Level background layers (hills, mountains, clouds)
// Shows the art as black lines on white paper, and fades to its real colors as _BackgroundColorAmount goes 0 → 1.
// _BackgroundColorAmount is a global value set every frame by FlightBackground.
Shader "HitYa/SketchToColor"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _PaperColor ("Paper Color", Color) = (1, 1, 1, 1)
        _InkColor ("Ink Color", Color) = (0.12, 0.12, 0.14, 1)
        _InkBelow ("Ink Below Brightness", Range(0, 1)) = 0.2
        _PaperAbove ("Paper Above Brightness", Range(0, 1)) = 0.4
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "CanUseSpriteAtlas" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _PaperColor;
                half4 _InkColor;
                half _InkBelow;
                half _PaperAbove;
            CBUFFER_END

            // Set from script with Shader.SetGlobalFloat, shared by every background material
            half _BackgroundColorAmount;

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                output.color = input.color;     // vector sprites keep their fill colors here
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // Vector sprites have no texture: their colors are only in the vertices.
                // Don't sample _MainTex: on phones an empty texture slot reads as black, which drew every layer black.
                half4 color = input.color;

                // Dark parts (lines) become ink, bright parts (fills) become paper
                half brightness = dot(color.rgb, half3(0.299, 0.587, 0.114));
                half ink = 1 - smoothstep(_InkBelow, _PaperAbove, brightness);
                half3 sketch = lerp(_PaperColor.rgb, _InkColor.rgb, ink);

                // SVG colors are stored as sRGB; the project renders in Linear color space
                #if !defined(UNITY_COLORSPACE_GAMMA)
                color.rgb = SRGBToLinear(color.rgb);
                #endif

                color.rgb = lerp(sketch, color.rgb, saturate(_BackgroundColorAmount));
                return color;
            }
            ENDHLSL
        }
    }
}
