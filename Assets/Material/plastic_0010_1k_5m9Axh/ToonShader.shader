
Shader "Custom/RealisticStylizedWater"
{
    Properties
    {
        _WaterColor ("Water Color", Color) = (0.12, 0.38, 0.65, 1)
        _DeepColor ("Deep Water", Color) = (0.015, 0.10, 0.25, 1)
        _ReflectionColor ("Sky Reflection", Color) = (0.55, 0.78, 0.95, 1)
        _FoamColor ("Foam Color", Color) = (0.85, 0.96, 1, 1)

        _WaveSpeed ("Wave Speed", Float) = 1.2
        _WaveScale ("Wave Scale", Float) = 1.5
        _WaveHeight ("Wave Height", Range(0, 0.5)) = 0.08
        _NormalStrength ("Normal Strength", Range(0, 3)) = 1.2

        _RefractionStrength ("Refraction", Range(0, 0.1)) = 0.025
        _Transparency ("Transparency", Range(0, 1)) = 0.65
        _ReflectionStrength ("Reflection", Range(0, 2)) = 0.8
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 4

        _Glossiness ("Glossiness", Range(0, 1)) = 0.95
        _SpecularStrength ("Sun Highlights", Range(0, 3)) = 1.5

        _FoamDistance ("Foam Distance", Range(0.01, 2)) = 0.25
        _FoamStrength ("Foam Strength", Range(0, 1)) = 0.5

        _CausticsStrength ("Light Patterns", Range(0, 2)) = 0.6
        _CausticsScale ("Light Pattern Scale", Float) = 8
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        Pass
        {
            Name "RealisticWater"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 screenPos : TEXCOORD2;
                float2 uv : TEXCOORD3;
            };

            CBUFFER_START(UnityPerMaterial)

                float4 _WaterColor;
                float4 _DeepColor;
                float4 _ReflectionColor;
                float4 _FoamColor;

                float _WaveSpeed;
                float _WaveScale;
                float _WaveHeight;
                float _NormalStrength;

                float _RefractionStrength;
                float _Transparency;
                float _ReflectionStrength;
                float _FresnelPower;

                float _Glossiness;
                float _SpecularStrength;

                float _FoamDistance;
                float _FoamStrength;

                float _CausticsStrength;
                float _CausticsScale;

            CBUFFER_END

            // PROCEDURAL WATER WAVES

            float WaveHeight(float2 p)
            {
                float t = _Time.y * _WaveSpeed;

                float w1 = sin(p.x * 1.7 + t);
                float w2 = cos(p.y * 1.3 + t * 0.8);

                float w3 = sin(
                    (p.x + p.y) * 2.2 - t * 1.3
                );

                float w4 = cos(
                    (p.x - p.y) * 3.0 + t * 0.7
                );

                return (w1 * w2 * 0.5 + w3 * 0.3 + w4 * 0.2)
                    * _WaveHeight;
            }

            float Hash21(float2 p)
            {
                return frac(
                    sin(dot(p, float2(127.1, 311.7)))
                    * 43758.5453
                );
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);

                f = f * f * (3.0 - 2.0 * f);

                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));

                return lerp(
                    lerp(a, b, f.x),
                    lerp(c, d, f.x),
                    f.y
                );
            }

            Varyings vert(Attributes input)
            {
                Varyings output;

                float3 worldPos = TransformObjectToWorld(
                    input.positionOS.xyz
                );

                float height = WaveHeight(
                    worldPos.xz * _WaveScale
                );

                worldPos.y += height;

                output.positionCS = TransformWorldToHClip(worldPos);

                output.worldPos = worldPos;

                output.normalWS = TransformObjectToWorldNormal(
                    input.normalOS
                );

                output.screenPos = ComputeScreenPos(
                    output.positionCS
                );

                output.uv = input.uv;

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float time = _Time.y * _WaveSpeed;

                float3 viewDir = normalize(
                    GetCameraPositionWS() - input.worldPos
                );

                // SCREEN UV

                float2 screenUV =
                    input.screenPos.xy / input.screenPos.w;

                // PROCEDURAL NORMALS

                float2 p = input.worldPos.xz * _WaveScale;

                float eps = 0.025;

                float h = WaveHeight(p);

                float hx = WaveHeight(p + float2(eps, 0));
                float hz = WaveHeight(p + float2(0, eps));

                float3 waveNormal = normalize(
                    float3(
                        -(hx - h) / eps,
                        1,
                        -(hz - h) / eps
                    )
                );

                waveNormal = normalize(
                    lerp(
                        float3(0, 1, 0),
                        waveNormal,
                        _NormalStrength
                    )
                );

                // REFRACTION

                float2 distortion = waveNormal.xz
                    * _RefractionStrength;

                float2 refractedUV = saturate(
                    screenUV + distortion
                );

                float3 sceneColor = SampleSceneColor(
                    refractedUV
                );

                // WATER DEPTH

                float sceneDepth = SampleSceneDepth(
                    screenUV
                );

                float sceneEyeDepth = LinearEyeDepth(
                    sceneDepth,
                    _ZBufferParams
                );

                float waterEyeDepth = -TransformWorldToView(
                    input.worldPos
                ).z;

                float thickness = max(
                    0,
                    sceneEyeDepth - waterEyeDepth
                );

                // DEPTH COLOR

                float depthFactor = saturate(
                    thickness * 0.3
                );

                float3 waterColor = lerp(
                    _WaterColor.rgb,
                    _DeepColor.rgb,
                    depthFactor
                );

                // TRANSPARENCY

                float3 finalColor = lerp(
                    sceneColor,
                    waterColor,
                    _Transparency
                );

                // FRESNEL REFLECTION

                float fresnel = pow(
                    1.0 - saturate(
                        dot(waveNormal, viewDir)
                    ),
                    _FresnelPower
                );

                float3 reflection = _ReflectionColor.rgb;

                finalColor = lerp(
                    finalColor,
                    reflection,
                    fresnel * _ReflectionStrength
                );

                // SUN SPECULAR HIGHLIGHTS

                float3 lightDir = normalize(
                    float3(0.35, 0.85, 0.25)
                );

                float3 halfDir = normalize(
                    lightDir + viewDir
                );

                float specular = pow(
                    saturate(dot(waveNormal, halfDir)),
                    lerp(32, 256, _Glossiness)
                );

                finalColor += specular
                    * _SpecularStrength;

                // ANIMATED CAUSTICS PATTERN

                float2 causticUV =
                    input.worldPos.xz * _CausticsScale;

                float c1 = Noise(
                    causticUV + float2(time * 0.35, time * 0.2)
                );

                float c2 = Noise(
                    causticUV * 1.7
                    - float2(time * 0.25, time * 0.4)
                );

                float caustics = pow(
                    saturate(1.0 - abs(c1 - c2)),
                    8
                );

                finalColor += caustics
                    * _CausticsStrength
                    * 0.12;

                // SHORE FOAM

                float foam = 1.0 - smoothstep(
                    0,
                    _FoamDistance,
                    thickness
                );

                foam *= _FoamStrength;

                finalColor = lerp(
                    finalColor,
                    _FoamColor.rgb,
                    foam
                );

                return half4(
                    finalColor,
                    _Transparency
                );
            }

            ENDHLSL
        }
    }
}
