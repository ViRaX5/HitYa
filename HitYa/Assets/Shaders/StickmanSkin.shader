// StickmanSkin.shader (Assets/Shaders): material for a stickman skin, one material per skin in Assets/Materials
// Recolors the normal stickman sprites, so a skin works on every animation without new drawings:
// white (the head) gets the head colors, black lines (the body) get the body colors, and a dark outline goes around both.
// The face stays black. See-through pixels (shadow, motion lines) are not changed.
Shader "HitYa/StickmanSkin"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _HeadColor ("Head Color", Color) = (1, 1, 1, 1)
        _HeadColor2 ("Head Color 2", Color) = (1, 1, 1, 1)
        _BodyColor ("Body Color", Color) = (0, 0, 0, 1)
        _BodyColor2 ("Body Color 2", Color) = (0, 0, 0, 1)
        _OutlineColor ("Outline Color", Color) = (0.05, 0.05, 0.08, 1)
        _GlowColor ("Glow Color (alpha 0 = no glow)", Color) = (0, 0, 0, 0)
        [Enum(Shine, 0, Stripes, 1, Flames, 2)] _Pattern ("Pattern", Float) = 0
        _Grid ("Frames In The Sheet (columns, rows)", Vector) = (8, 2, 0, 0)
        _OutlineWidth ("Outline Width (pixels)", Float) = 3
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
            float4 _MainTex_TexelSize;

            CBUFFER_START(UnityPerMaterial)
                half4 _HeadColor;
                half4 _HeadColor2;
                half4 _BodyColor;
                half4 _BodyColor2;
                half4 _OutlineColor;
                half4 _GlowColor;
                float4 _Grid;
                float _Pattern;
                float _OutlineWidth;
            CBUFFER_END

            static const float FrameHeight = 320;   // pixels, the same in every stickman sheet
            static const float FaceWidth = 3;       // black this close to white (the face) stays black
            static const float GlowWidth = 9;
            static const float2 directions[8] =
            {
                float2(1, 0), float2(0.707, 0.707), float2(0, 1), float2(-0.707, 0.707),
                float2(-1, 0), float2(-0.707, -0.707), float2(0, -1), float2(0.707, -0.707)
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            // x = how solid the pixel is (0 for the shadow and the motion lines), y = how white
            half2 Read(float2 uv)
            {
                half4 color = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0);
                half solid = smoothstep(0.55, 0.9, color.a);
                return half2(solid, solid * color.g);
            }

            // 0 = first color, 1 = second color. place is 0-1 inside the frame
            half Pattern(float2 place)
            {
                if (_Pattern < 0.5)                 // metal: still reflections, and a band of light that passes over it
                {
                    float band = frac((place.x + place.y) * 0.8 - _Time.y * 0.35);
                    float light = smoothstep(0.0, 0.12, band) * (1 - smoothstep(0.16, 0.28, band));
                    float reflection = 0.5 + 0.5 * sin((place.y - place.x * 0.6) * 38);
                    return max(light, reflection * reflection * 0.65);
                }
                if (_Pattern < 1.5)                 // candy cane stripes
                {
                    float stripe = abs(frac((place.x + place.y) * 13) - 0.5) * 2;
                    return smoothstep(0.42, 0.58, stripe);
                }
                // flames that climb
                float wave = sin(place.x * 60 + sin(place.y * 40 - _Time.y * 7) * 1.5) * 0.5
                           + sin(place.y * 75 - _Time.y * 9 + place.x * 25) * 0.5;
                return smoothstep(-0.15, 0.25, wave);
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half2 center = Read(input.uv);
                float aspect = _MainTex_TexelSize.x / _MainTex_TexelSize.y;     // height / width of the sheet
                float2 pixel = float2(aspect, 1) / (FrameHeight * _Grid.y);

                half outline = center.x;
                half nearWhite = center.y;
                half glow = 0;
                for (int i = 0; i < 8; i++)
                {
                    half2 close = Read(input.uv + directions[i] * pixel * _OutlineWidth);
                    half2 face = Read(input.uv + directions[i] * pixel * FaceWidth);
                    outline = max(outline, close.x);
                    nearWhite = max(nearWhite, face.y);
                    glow += Read(input.uv + directions[i] * pixel * GlowWidth).x;
                }

                half pattern = Pattern(frac(input.uv * _Grid.xy) / _Grid.xy * float2(_Grid.y / aspect, _Grid.y));
                half3 head = lerp(_HeadColor.rgb, _HeadColor2.rgb, pattern);
                half3 body = lerp(_BodyColor.rgb, _BodyColor2.rgb, pattern);

                // Body line, or the face's black; then the white of the head on top; the outline around everything
                half3 ink = lerp(body, _OutlineColor.rgb, smoothstep(0.3, 0.7, nearWhite));
                half3 stickman = lerp(ink, head, center.x > 0 ? center.y / center.x : 0);
                half3 drawn = lerp(_OutlineColor.rgb, stickman, center.x);

                // Outside the stickman: the glow, or the sheet's own see-through pixels
                half glowAlpha = saturate(glow / 4) * _GlowColor.a;
                half4 outside = glowAlpha > color.a ? half4(_GlowColor.rgb, glowAlpha) : color;

                half4 result = half4(lerp(outside.rgb, drawn, outline), lerp(outside.a, 1, outline));
                return result * input.color;
            }
            ENDHLSL
        }
    }
}
