Shader "Custom/PoolWaterURP_RefractionFoam_Underwater"
{
    Properties
    {
        [Header(Water Color)]
        _ShallowColor ("Shallow Tint", Color) = (0.12, 0.48, 0.57, 1)
        _DeepColor ("Deep Tint", Color) = (0.035, 0.22, 0.29, 1)
        _ShallowOpacity ("Shallow Tint Strength", Range(0, 0.5)) = 0.10
        _DeepOpacity ("Deep Tint Strength", Range(0, 0.65)) = 0.24
        _DepthDistance ("Depth Transition", Range(0.5, 20)) = 6

        [Header(Refraction)]
        _Refraction ("Refraction Strength", Range(0, 0.08)) = 0.018
        _RefractionDepth ("Refraction Fade", Range(0.1, 5)) = 1.2

        [Header(Underwater View)]
        _UnderwaterTint ("Underwater Tint", Color) = (0.12, 0.48, 0.62, 1)
        _UnderwaterWaveStrength ("Underwater Wave Visibility", Range(0, 2)) = 1.15
        _UnderwaterWaveScale ("Underwater Wave Scale", Range(0.2, 5)) = 1.6

        [Header(Waves)]
        _WaveSpeed ("Wave Speed", Range(0, 3)) = 0.8
        _WaveScale ("Wave Scale", Range(0.1, 4)) = 1.1
        _WaveHeight ("Vertex Wave Height", Range(0, 0.2)) = 0.025
        _NormalStrength ("Normal Strength", Range(0.1, 4)) = 1.7
        _WaveContrast ("Wave Contrast", Range(0, 1)) = 0.24

        [Header(Surface Highlights)]
        _HighlightColor ("Highlight Color", Color) = (0.78, 0.91, 0.94, 1)
        _HighlightStrength ("Highlight Strength", Range(0, 0.7)) = 0.17
        _HighlightScale ("Highlight Scale", Range(0.5, 5)) = 1.8

        [Header(Foam)]
        _FoamColor ("Foam Color", Color) = (0.82, 0.94, 0.96, 1)
        _FoamWidth ("Foam Width", Range(0.01, 1.5)) = 0.20
        _FoamStrength ("Foam Strength", Range(0, 1)) = 0.45
        _FoamScale ("Foam Breakup", Range(1, 12)) = 4.0
        _FoamSpeed ("Foam Speed", Range(0, 1)) = 0.2
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
        }

        Pass
        {
            Name "PoolWaterRefraction"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            struct Attributes { float4 positionOS : POSITION; };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _ShallowColor, _DeepColor, _HighlightColor, _FoamColor;
                float4 _UnderwaterTint;
                float _UnderwaterWaveStrength, _UnderwaterWaveScale;
                float _ShallowOpacity, _DeepOpacity, _DepthDistance;
                float _Refraction, _RefractionDepth;
                float _WaveSpeed, _WaveScale, _WaveHeight, _NormalStrength, _WaveContrast;
                float _HighlightStrength, _HighlightScale;
                float _FoamWidth, _FoamStrength, _FoamScale, _FoamSpeed;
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
                return lerp(lerp(Hash21(id), Hash21(id + float2(1,0)), f.x),
                            lerp(Hash21(id + float2(0,1)), Hash21(id + float2(1,1)), f.x), f.y);
            }

            float FBM(float2 p)
            {
                return Noise(p) * 0.57 + Noise(p * 2.02 + 13.1) * 0.29
                     + Noise(p * 4.03 - 8.4) * 0.14;
            }

            float WaveH(float2 p)
            {
                float t = _Time.y * _WaveSpeed;
                float2 q = p * _WaveScale;
                float a = sin(dot(q, normalize(float2(1.0, 0.32))) * 1.7 + t);
                float b = sin(dot(q, normalize(float2(-0.42, 1.0))) * 2.2 - t * 0.72);
                float c = sin(dot(q, normalize(float2(0.7, 1.0))) * 2.8 + t * 0.43);
                return (a * 0.48 + b * 0.32 + c * 0.20) * _WaveHeight;
            }

            float3 WaterNormal(float2 p)
            {
                float e = 0.035;
                float h = WaveH(p);
                float hx = WaveH(p + float2(e, 0));
                float hz = WaveH(p + float2(0, e));

                float2 q = p * _HighlightScale;
                float t = _Time.y * _WaveSpeed;
                float2 drift = float2(t * 0.16, -t * 0.12);
                float n = FBM(q + drift);
                float nx = FBM(q + float2(e * _HighlightScale, 0) + drift);
                float nz = FBM(q + float2(0, e * _HighlightScale) + drift);

                float3 normalWS = float3(-(hx-h)/e, 1, -(hz-h)/e);
                normalWS.xz += float2(-(nx-n), -(nz-n)) * _NormalStrength * 2.0;
                return normalize(normalWS);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(v.positionOS.xyz);
                world.y += WaveH(world.xz);
                o.positionWS = world;
                o.positionCS = TransformWorldToHClip(world);
                o.screenPos = ComputeScreenPos(o.positionCS);
                return o;
            }

            half4 Frag(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                bool frontFace = IS_FRONT_VFACE(face, true, false);
                float2 screenUV = i.screenPos.xy / max(i.screenPos.w, 0.0001);
                float rawDepth = SampleSceneDepth(screenUV);
                float sceneEye = LinearEyeDepth(rawDepth, _ZBufferParams);
                float waterEye = -TransformWorldToView(i.positionWS).z;
                float thickness = max(0.0, sceneEye - waterEye);
                float depth01 = saturate(thickness / max(_DepthDistance, 0.001));

                float2 p = i.positionWS.xz;
                float t = _Time.y;
                float3 N = WaterNormal(p);

                // Distort the actual camera opaque texture: submerged tiles/objects bend under the waves.
                float2 refractOffset = N.xz * _Refraction;
                refractOffset *= saturate(thickness / max(_RefractionDepth, 0.001));
                float2 refractedUV = clamp(screenUV + refractOffset, 0.001, 0.999);

                // Avoid sampling geometry in front of the water surface.
                float refractedRawDepth = SampleSceneDepth(refractedUV);
                float refractedEye = LinearEyeDepth(refractedRawDepth, _ZBufferParams);
                float validRefraction = step(waterEye - 0.02, refractedEye);
                refractedUV = lerp(screenUV, refractedUV, validRefraction);

                float3 sceneColor = SampleSceneColor(refractedUV);
                float3 waterTint = lerp(_ShallowColor.rgb, _DeepColor.rgb,
                                        smoothstep(0.05, 0.95, depth01));
                float tintAmount = lerp(_ShallowOpacity, _DeepOpacity, depth01);
                float3 col = lerp(sceneColor, waterTint, tintAmount);

                // Broad, moving wave bands rather than repeated dots.
                float w1 = sin(dot(p, normalize(float2(1.0, 0.28))) * 4.2 * _WaveScale + t * _WaveSpeed * 1.2);
                float w2 = sin(dot(p, normalize(float2(-0.36, 1.0))) * 5.1 * _WaveScale - t * _WaveSpeed * 0.83);
                float warp = (FBM(p * 1.25 + float2(t * 0.12, -t * 0.09)) - 0.5) * 1.3;
                float bands = saturate(0.5 + (w1 * 0.55 + w2 * 0.35 + warp) * 0.28);
                float streak = pow(saturate(0.5 + 0.5 * w1), 8.0) * 0.55
                             + pow(saturate(0.5 + 0.5 * w2), 10.0) * 0.45;
                float highlight = saturate(streak * (0.35 + (1.0 - N.y) * 0.65));
                col *= 1.0 + (bands - 0.5) * _WaveContrast;
                col = lerp(col, _HighlightColor.rgb, highlight * _HighlightStrength);

                // When the camera is below the water plane, show moving light patterns
                // on the underside of the surface instead of hiding the back face.
                if (!frontFace)
                {
                    float2 underUV = p * _UnderwaterWaveScale;
                    float underT = t * 0.42;
                    float2 flowA = underUV + float2(underT, -underT * 0.63);
                    float2 flowB = underUV * 1.47 + float2(-underT * 0.71, underT * 0.48);
                    float underA = FBM(flowA);
                    float underB = FBM(flowB + 5.7);
                    float underMix = underA * 0.58 + underB * 0.42;
                    float underRidge = 1.0 - abs(underMix - 0.52) * 4.2;
                    float underGlow = smoothstep(0.18, 0.88, underRidge);
                    float3 underside = lerp(col, _UnderwaterTint.rgb, 0.22);
                    underside += _HighlightColor.rgb * underGlow * (_UnderwaterWaveStrength * 0.20);
                    col = underside;
                }

                // Broken, soft foam only where the water surface meets nearby pool geometry.
                float edge = 1.0 - smoothstep(0.0, max(_FoamWidth, 0.001), thickness);
                float foamNoise = FBM(p * _FoamScale + float2(t * _FoamSpeed, -t * _FoamSpeed * 0.6));
                float foamBreakup = smoothstep(0.42, 0.70, foamNoise);
                float foam = frontFace ? saturate(edge * foamBreakup * _FoamStrength) : 0.0;
                col = lerp(col, _FoamColor.rgb, foam);

                // The opaque scene has already been sampled and refracted above.
                // Output it fully so the original undistorted scene does not show through as a ghost image.
                // Visual transparency comes from seeing the sampled sceneColor through the water tint.
                return half4(saturate(col), 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
