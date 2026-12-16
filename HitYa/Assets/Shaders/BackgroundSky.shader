// BackgroundSky.shader (Assets/Shaders): material for the sky behind the Level background
// A smooth gradient from light blue at the horizon to deep blue higher up, so it never pixelates at any zoom.
// Starts as white paper and fades to blue with _BackgroundColorAmount (set by FlightBackground).
Shader "HitYa/BackgroundSky"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _HorizonColor ("Horizon Color", Color) = (0.80, 0.89, 0.97, 1)
        _TopColor ("Top Color", Color) = (0.25, 0.44, 0.71, 1)
        _SkyHeight ("Height To Top Color", Float) = 35
        _PaperColor ("Paper Color", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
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

            struct Attributes
            {
                float3 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float worldY : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _HorizonColor;
                half4 _TopColor;
                float _SkyHeight;
                half4 _PaperColor;
            CBUFFER_END

            // Set from script with Shader.SetGlobalFloat
            half _BackgroundColorAmount;
            float _BackgroundHorizonY;

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.worldY = TransformObjectToWorld(input.positionOS).y;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // The sky gets deeper blue the higher the camera looks
                float height = saturate((input.worldY - _BackgroundHorizonY) / _SkyHeight);
                half3 sky = lerp(_HorizonColor.rgb, _TopColor.rgb, height);
                return half4(lerp(_PaperColor.rgb, sky, saturate(_BackgroundColorAmount)), 1);
            }
            ENDHLSL
        }
    }
}
