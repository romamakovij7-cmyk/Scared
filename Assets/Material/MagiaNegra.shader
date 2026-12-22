Shader "Custom/MagicPlasmaSphere"
{
    Properties
    {
        [Header(Colors)]
        [HDR] _CoreColor ("Core Color (Center)", Color) = (4.0, 2.5, 4.5, 1.0)
        [HDR] _EdgeColor ("Fresnel Edge Color", Color) = (2.2, 0.6, 3.5, 1.0)
        [HDR] _PlasmaColor ("Lightning / Plasma Color", Color) = (3.0, 1.2, 4.0, 1.0)
        _BaseColor ("Inner Base Tint", Color) = (0.25, 0.05, 0.45, 0.35)

        [Header(Fresnel and Core)]
        _FresnelPower ("Edge Glow Power", Range(0.5, 10.0)) = 3.2
        _CoreSize ("Core Radius", Range(0.1, 1.0)) = 0.45
        _CoreSharpness ("Core Sharpness", Range(1.0, 15.0)) = 6.0

        [Header(Plasma and Animation)]
        _NoiseScale ("Plasma Scale", Float) = 3.5
        _Speed ("Animation Speed", Float) = 1.2
        _PlasmaSharpness ("Lightning Thinness", Range(1.0, 15.0)) = 6.5
        _Distortion ("Vertex Wobble Amount", Range(0.0, 0.2)) = 0.025
    }

    SubShader
    {
        Tags 
        { 
            "RenderType"="Transparent" 
            "Queue"="Transparent" 
            "RenderPipeline"="UniversalPipeline" 
        }

        Blend SrcAlpha One // Адитивне змішування для яскравого магічного світіння
        ZWrite Off
        Cull Back

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 viewDirWS : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _CoreColor;
                float4 _EdgeColor;
                float4 _PlasmaColor;
                float4 _BaseColor;
                float _FresnelPower;
                float _CoreSize;
                float _CoreSharpness;
                float _NoiseScale;
                float _Speed;
                float _PlasmaSharpness;
                float _Distortion;
            CBUFFER_END

            // --- 3D Процедурний шум для плазми ---
            float hash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float noise3D(float3 x)
            {
                float3 i = floor(x);
                float3 f = frac(x);
                f = f * f * (3.0 - 2.0 * f);

                return lerp(
                    lerp(lerp(hash(i + float3(0,0,0)), hash(i + float3(1,0,0)), f.x),
                         lerp(hash(i + float3(0,1,0)), hash(i + float3(1,1,0)), f.x), f.y),
                    lerp(lerp(hash(i + float3(0,0,1)), hash(i + float3(1,0,1)), f.x),
                         lerp(hash(i + float3(0,1,1)), hash(i + float3(1,1,1)), f.x), f.y),
                    f.z);
            }

            // Ridge FBM — створює гострі лінії, схожі на електричні розряди
            float plasmaNoise(float3 p)
            {
                float value = 0.0;
                float amp = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    float n = noise3D(p);
                    n = 1.0 - abs(n * 2.0 - 1.0); // Інверсія для ефекту блискавок
                    value += n * amp;
                    p *= 2.15;
                    amp *= 0.5;
                }
                return value;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                
                // Легка пульсація та деформація поверхні сфери
                float time = _Time.y * _Speed;
                float wobble = noise3D(IN.positionOS.xyz * 3.0 + time) * _Distortion;
                float3 displacedPos = IN.positionOS.xyz + IN.normalOS * wobble;

                OUT.positionOS = IN.positionOS.xyz;
                OUT.positionHCS = TransformObjectToHClip(displacedPos);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                
                float3 posWS = TransformObjectToWorld(displacedPos);
                OUT.viewDirWS = GetWorldSpaceNormalizeViewDir(posWS);

                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 normal = normalize(IN.normalWS);
                float3 viewDir = normalize(IN.viewDirWS);
                
                // Кут між камерою та нормаллю (1 в центрі, 0 по краях)
                float NdotV = saturate(dot(normal, viewDir));

                // 1. Яскраве ядро в центрі сфери
                float coreMask = pow(smoothstep(1.0 - _CoreSize, 1.0, NdotV), _CoreSharpness);

                // 2. Ефект Френеля (світіння контуру сфери)
                float fresnel = pow(1.0 - NdotV, _FresnelPower);

                // 3. Анімовані розряди плазми (два шари, що рухаються назустріч)
                float time = _Time.y * _Speed;
                float3 samplePos1 = IN.positionOS * _NoiseScale + float3(time * 0.4, -time * 0.6, time * 0.2);
                float3 samplePos2 = IN.positionOS * (_NoiseScale * 1.4) - float3(time * 0.3, time * 0.5, -time * 0.4);
                
                float n1 = plasmaNoise(samplePos1);
                float n2 = plasmaNoise(samplePos2);
                float lightning = pow(saturate(n1 * n2 * 1.4), _PlasmaSharpness);

                // Збираємо всі кольори разом
                float3 finalColor = _BaseColor.rgb;
                finalColor += _PlasmaColor.rgb * lightning * 2.5;
                finalColor += _EdgeColor.rgb * fresnel * 1.8;
                finalColor += _CoreColor.rgb * coreMask;

                // Загальна прозорість
                float alpha = saturate(_BaseColor.a + fresnel + lightning + coreMask);

                return half4(finalColor, alpha);
            }
            ENDHLSL
        }
    }
}