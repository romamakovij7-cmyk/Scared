Shader "Custom/PoolCausticsOverlayURP"
{
    Properties
    {
        [Header(Caustics)]
        _CausticsColor ("Caustics Color", Color) = (0.62, 0.88, 1.0, 1)
        _Intensity ("Brightness", Range(0, 4)) = 1.35
        _Scale ("Pattern Scale", Range(0.2, 5)) = 1.15
        _Speed ("Animation Speed", Range(0, 3)) = 0.55
        _Sharpness ("Pattern Sharpness", Range(2, 35)) = 13
        _Blur ("Soft Blur", Range(0.2, 3)) = 1.25
        _Warp ("Water Distortion", Range(0, 2)) = 0.75
        _Contrast ("Pattern Contrast", Range(0.2, 3)) = 1.15
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry+1"
            "RenderType" = "Opaque"
        }

        Pass
        {
            Name "AnimatedPoolCaustics"
            Tags { "LightMode" = "UniversalForward" }

            // Draw on the pool floor during the opaque pass so URP's Opaque Texture
            // contains the caustics. The water shader can then refract this floor lighting.
            Blend One One
            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _CausticsColor;
                float _Intensity, _Scale, _Speed, _Sharpness;
                float _Blur, _Warp, _Contrast;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 id = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(id);
                float b = Hash21(id + float2(1, 0));
                float c = Hash21(id + float2(0, 1));
                float d = Hash21(id + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float FBM(float2 p)
            {
                return Noise(p) * 0.57
                     + Noise(p * 2.03 + 7.1) * 0.29
                     + Noise(p * 4.07 - 3.4) * 0.14;
            }

            // Animated cellular caustic network. The gap between the two nearest
            // moving feature points creates irregular connected light paths.
            float CausticField(float2 p, float time)
            {
                float2 id = floor(p);
                float2 f = frac(p);
                float nearest = 10.0;
                float secondNearest = 10.0;

                [unroll]
                for (int y = -1; y <= 1; y++)
                {
                    [unroll]
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 cell = float2(x, y);
                        float2 cellID = id + cell;
                        float seed = Hash21(cellID);

                        float2 motion = 0.5 + 0.22 * float2(
                            sin(time * 0.73 + seed * 6.2831),
                            cos(time * 0.61 + seed * 9.17)
                        );

                        float2 delta = cell + motion - f;
                        float d = length(delta);

                        if (d < nearest)
                        {
                            secondNearest = nearest;
                            nearest = d;
                        }
                        else if (d < secondNearest)
                        {
                            secondNearest = d;
                        }
                    }
                }

                float edge = max(secondNearest - nearest, 0.0);
                float thinLine = exp(-edge * _Sharpness);
                float softGlow = exp(-edge * (_Sharpness * 0.30 + 1.0));
                return saturate(thinLine * 0.72 + softGlow * _Blur * 0.16);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float time = _Time.y * _Speed;
                float2 worldUV = i.positionWS.xz * _Scale;

                // Slow, overlapping distortion imitates sunlight bending through waves.
                float2 warpUV = worldUV * 0.48;
                float2 distortion;
                distortion.x = FBM(warpUV + float2(time * 0.22, -time * 0.13)) - 0.5;
                distortion.y = FBM(warpUV + float2(8.3 - time * 0.15, 2.7 + time * 0.19)) - 0.5;

                float2 p = worldUV + distortion * _Warp * 1.8;
                float fieldA = CausticField(p, time);
                float fieldB = CausticField(p * 1.37 + 5.2, time * 0.83);
                float pattern = fieldA * 0.72 + fieldB * 0.28;

                // Broad low-frequency illumination keeps the pattern soft, not dotted.
                float broad = FBM(p * 0.32 + float2(time * 0.08, -time * 0.06));
                pattern *= lerp(0.72, 1.18, broad);
                pattern = pow(saturate(pattern), max(_Contrast, 0.01));

                float light = pattern * _Intensity;
                return half4(_CausticsColor.rgb * light, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
