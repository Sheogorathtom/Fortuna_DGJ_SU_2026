// Ретро-фильтр в духе Inscryption для URP Full Screen Pass Renderer Feature (Unity 6, URP 17).
// Только изображение: игровая логика не затронута. Screen Space - Overlay UI рисуется после прохода и остаётся чётким.
// Порядок: пикселизация → хроматическая аберрация → насыщенность → тепло → контраст → Bayer + постеризация → виньетка → строки → зерно.
Shader "Fortuna/InscryptionRetro"
{
    Properties
    {
        [Header(General)]
        _Intensity ("Intensity (0 = off)", Range(0, 1)) = 1

        [Header(Pixelation)]
        _PixelHeight ("Pixel Height (virtual rows)", Range(90, 1080)) = 540

        [Header(Palette)]
        _ColorLevels ("Color Levels", Range(2, 64)) = 12
        _Dithering ("Bayer Dithering", Range(0, 1)) = 0.65
        _Saturation ("Saturation", Range(0, 2)) = 0.75
        _Warmth ("Warmth", Range(-1, 1)) = 0.35
        _Contrast ("Contrast", Range(0.5, 2)) = 1.08

        [Header(Analog)]
        _Vignette ("Vignette", Range(0, 1)) = 0.35
        _FilmGrain ("Film Grain", Range(0, 0.2)) = 0.025
        _Scanlines ("Scanlines", Range(0, 0.3)) = 0.025
        _ChromaticAberration ("Chromatic Aberration", Range(0, 2)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off
        Blend Off

        Pass
        {
            Name "InscryptionRetro"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _Intensity;
            float _PixelHeight;
            float _ColorLevels;
            float _Dithering;
            float _Saturation;
            float _Warmth;
            float _Contrast;
            float _Vignette;
            float _FilmGrain;
            float _Scanlines;
            float _ChromaticAberration;

            // 4x4 Bayer: порог в [0,1).
            static const float BayerMatrix[16] =
            {
                 0.0 / 16.0,  8.0 / 16.0,  2.0 / 16.0, 10.0 / 16.0,
                12.0 / 16.0,  4.0 / 16.0, 14.0 / 16.0,  6.0 / 16.0,
                 3.0 / 16.0, 11.0 / 16.0,  1.0 / 16.0,  9.0 / 16.0,
                15.0 / 16.0,  7.0 / 16.0, 13.0 / 16.0,  5.0 / 16.0
            };

            float Hash12(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float3 ToGamma(float3 c)
            {
            #ifdef UNITY_COLORSPACE_GAMMA
                return c;
            #else
                return LinearToSRGB(c);
            #endif
            }

            float3 FromGamma(float3 c)
            {
            #ifdef UNITY_COLORSPACE_GAMMA
                return c;
            #else
                return SRGBToLinear(c);
            #endif
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.texcoord;                              // с учётом _BlitScaleBias
                float2 screenUv = input.positionCS.xy / _ScreenParams.xy; // 0..1 по экрану
                float4 source = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv);
                if (_Intensity <= 0.0001) return source;

                // Виртуальное разрешение с сохранением пропорций экрана.
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float2 res = float2(max(1.0, round(_PixelHeight * aspect)), _PixelHeight);
                bool pixelate = _PixelHeight < _ScreenParams.y - 0.5;
                float2 cell = floor(screenUv * res);
                float2 snapped = pixelate ? (cell + 0.5) / res : screenUv;
                float2 sampleUv = uv + (snapped - screenUv) * _BlitScaleBias.xy;

                // Хроматическая аберрация: смещение каналов от центра (в долях виртуального пикселя).
                float2 dir = (snapped - 0.5);
                float2 shift = dir * (_ChromaticAberration / res.y) * _BlitScaleBias.xy;
                float3 col;
                col.r = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, sampleUv + shift).r;
                col.g = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, sampleUv).g;
                col.b = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, sampleUv - shift).b;

                col = ToGamma(saturate(col));

                // Насыщенность, тепло, контраст.
                float luma = dot(col, float3(0.299, 0.587, 0.114));
                col = lerp(luma.xxx, col, _Saturation);
                col *= float3(1.0 + 0.16 * _Warmth, 1.0 + 0.02 * _Warmth, 1.0 - 0.22 * _Warmth);
                col = (col - 0.5) * _Contrast + 0.5;
                col = saturate(col);

                // Ordered dither + постеризация.
                int2 ip = int2(cell) & 3;
                float bayer = BayerMatrix[ip.y * 4 + ip.x];
                float steps = max(1.0, _ColorLevels - 1.0);
                col = floor(col * steps + 0.5 + (bayer - 0.5) * _Dithering) / steps;
                col = saturate(col);

                // Виньетка (в экранных пропорциях).
                float2 centered = (screenUv - 0.5) * float2(aspect, 1.0);
                float vig = smoothstep(0.30, 0.95, length(centered));
                col *= 1.0 - _Vignette * vig;

                // Едва заметные строки на виртуальных пикселях.
                float scan = 0.5 + 0.5 * sin(screenUv.y * res.y * 6.28318);
                col *= 1.0 - _Scanlines * scan;

                // Плёночное зерно (пересчитывается ~12 раз в секунду, как на аналоговой плёнке).
                float grain = Hash12(cell + floor(_Time.y * 12.0) * 17.0) - 0.5;
                col += grain * _FilmGrain * 2.0;

                col = FromGamma(saturate(col));
                return half4(lerp(source.rgb, col, _Intensity), source.a);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
