Shader "Custom/UnderwaterSoftGodRayURP"
{
    Properties
    {
        _RayColor ("Ray Color", Color) = (0.42, 0.78, 1.0, 1)
        _Intensity ("Ray Intensity", Range(0, 1.5)) = 0.22
        _EdgeSoftness ("Soft Edges", Range(0.05, 0.49)) = 0.28
        _NoiseScale ("Noise Scale", Range(1, 18)) = 6
        _NoiseSpeed ("Noise Speed", Range(0, 1)) = 0.12
        _Breakup ("Ray Breakup", Range(0, 1)) = 0.35
        _LengthFade ("Length Fade", Range(0.1, 1)) = 0.78
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "SoftUnderwaterRay"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 posWS : TEXCOORD1; };

            CBUFFER_START(UnityPerMaterial)
                float4 _RayColor;
                float _Intensity, _EdgeSoftness, _NoiseScale, _NoiseSpeed, _Breakup, _LengthFade;
            CBUFFER_END

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.posWS = p.positionWS;
                o.uv = v.uv;
                return o;
            }

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float noise21(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash21(i), hash21(i + float2(1,0)), f.x),
                            lerp(hash21(i + float2(0,1)), hash21(i + float2(1,1)), f.x), f.y);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;

                // Soft gaussian-like cross section: no hard rectangular light columns.
                float across = abs(uv.x * 2.0 - 1.0);
                float profile = 1.0 - smoothstep(1.0 - _EdgeSoftness, 1.0, across);
                profile *= profile;

                // Broken, slowly drifting light caused by moving surface waves.
                float n = noise21(float2(uv.x * _NoiseScale + _Time.y * _NoiseSpeed,
                                          uv.y * (_NoiseScale * 0.55) - _Time.y * _NoiseSpeed * 0.7));
                float breakup = lerp(1.0, smoothstep(0.18, 0.88, n), _Breakup);

                // Strong near the water surface, gradually fades into the pool.
                float lengthFade = 1.0 - smoothstep(_LengthFade, 1.0, uv.y);
                float endFade = smoothstep(0.0, 0.08, uv.y);
                float flicker = 0.88 + 0.12 * sin(_Time.y * 1.1 + uv.x * 7.0 + uv.y * 4.0);

                float a = profile * breakup * lengthFade * endFade * flicker * _Intensity;
                return half4(_RayColor.rgb, saturate(a));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
