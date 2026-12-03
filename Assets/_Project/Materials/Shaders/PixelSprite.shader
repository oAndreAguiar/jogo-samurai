// Sprites em pé no cenário 3D (jogador, inimigos, objetos da vila) no visual "pixel art 3D".
// Recebem a cor do sol e das lanternas, escurecem quando o pé está na sombra
// (a sombra é lida na posição do pivô, para o sprite não sombrear a si mesmo)
// e projetam a própria silhueta como sombra no chão.
Shader "JogoJapones/PixelSprite"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite", 2D) = "white" {}
        _Cutoff ("Corte do alfa", Range(0, 1)) = 0.5
        _ShadowTint ("Cor da sombra", Color) = (0.45, 0.42, 0.62, 1)
        _Ambient ("Luz ambiente", Range(0, 1)) = 0.45
        _SunInfluence ("Força do sol", Range(0, 1)) = 0.6
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

    CBUFFER_START(UnityPerMaterial)
        float4 _MainTex_ST;
        half _Cutoff;
        half4 _ShadowTint;
        half _Ambient;
        half _SunInfluence;
    CBUFFER_END
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half4 color : COLOR;
                float3 pivotWS : TEXCOORD2;
                float fogFactor : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.uv = TRANSFORM_TEX(input.uv, _MainTex);
                o.color = input.color;
                // Pivô (pé) do sprite, um pouco acima do chão
                o.pivotWS = TransformObjectToWorld(float3(0, 0, 0)) + float3(0, 0.15, 0);
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.color;
                clip(albedo.a - _Cutoff);

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.pivotWS));
                half shade = sun.shadowAttenuation;
                // Ao sol: cor do sol (suavizada). Na sombra: mais escuro e puxado para a cor da sombra
                half3 sunLit = lerp(half3(1, 1, 1), sun.color, _SunInfluence);
                half3 shadowLit = sunLit * lerp(half3(1, 1, 1), _ShadowTint.rgb, 0.8h) * (1 - _Ambient);
                half3 lit = lerp(shadowLit, sunLit, shade);

                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light l = GetAdditionalLight(lightIndex, i.pivotWS, half4(1, 1, 1, 1));
                    lit += l.color * (ceil(l.distanceAttenuation * 3) / 3) * 0.6h;
                LIGHT_LOOP_END

                half3 color = albedo.rgb * lit;
                color = MixFog(color, i.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, _LightDirection, _LightDirection)));
                o.uv = TRANSFORM_TEX(input.uv, _MainTex);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
    }
}
