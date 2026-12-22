Shader "Custom/CrystalGlowURP"
{
    Properties
    {
        _BaseColor ("Crystal Color", Color) = (0.2, 0.8, 1.0, 1)
        _GlowColor ("Glow / Rim Color", Color) = (0.5, 1.0, 2.0, 1)
        _GlowIntensity ("Glow Intensity", Range(1, 10)) = 3.0
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 2.0
        _BaseMap ("Texture (Optional)", 2D) = "white" {}
    }

    SubShader
    {
        Tags 
        { 
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent" 
            "Queue" = "Transparent" 
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "UnlitPass"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS   : POSITION;
                float3 normalOS     : NORMAL;
                float2 uv           : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS   : SV_POSITION;
                float2 uv           : TEXCOORD0;
                float3 normalWS     : TEXCOORD1;
                float3 viewDirWS    : TEXCOORD2;
            };

            Texture2D _BaseMap;
            SamplerState sampler_BaseMap;

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _GlowColor;
                float _GlowIntensity;
                float _FresnelPower;
                float4 _BaseMap_ST;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS);

                output.positionCS = vertexInput.positionCS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.normalWS = normalInput.normalWS;
                
                float3 positionWS = vertexInput.positionWS;
                output.viewDirWS = GetWorldSpaceViewDir(positionWS);

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // Текстура + базовий колір
                half4 texColor = _BaseMap.Sample(sampler_BaseMap, input.uv) * _BaseColor;

                // Розрахунок ефекту Френеля (світіння по краях)
                float3 normalWS = normalize(input.normalWS);
                float3 viewDirWS = normalize(input.viewDirWS);
                float ndv = 1.0 - saturate(dot(normalWS, viewDirWS));
                float fresnel = pow(ndv, _FresnelPower);

                // Підсумкове світіння незалежно від Directional Light
                float3 emission = (_GlowColor.rgb * fresnel * _GlowIntensity) + (texColor.rgb * 0.5);

                half4 finalColor;
                finalColor.rgb = emission;
                finalColor.a = saturate(texColor.a + fresnel); // Напівпрозорість на краях

                return finalColor;
            }
            ENDHLSL
        }
    }
}