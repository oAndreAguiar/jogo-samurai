// Modelos 3D com cara de pixel art (estilo "pixel art 3D").
// Luz do sol em faixas (sem degradê suave), sombras projetadas, luzes pontuais (lanternas)
// também em faixas e um contorno de 1 pixel da tela feito pela técnica do casco invertido.
// Pensado para ser renderizado em baixa resolução pela PixelArtCamera.
Shader "JogoJapones/PixelToon"
{
    Properties
    {
        _BaseMap ("Textura", 2D) = "white" {}
        _BaseColor ("Cor", Color) = (1, 1, 1, 1)
        _Cutoff ("Corte do alfa (folhas)", Range(0, 1)) = 0.5
        _Bands ("Faixas de luz", Range(1, 6)) = 3
        _ShadowTint ("Cor da sombra", Color) = (0.45, 0.42, 0.62, 1)
        _Ambient ("Luz ambiente", Range(0, 1)) = 0.35
        [Toggle] _WorldTile ("Textura ladrilhada pelo mundo (chão)", Float) = 0
        _SideMap ("Textura das laterais (ladrilho; vazio = a mesma)", 2D) = "white" {}
        [Toggle] _UseSideMap ("Usar textura das laterais", Float) = 0
        _TilePixelsPerMeter ("Pixels da textura por metro (chão)", Float) = 22
        _OutlineWidth ("Contorno (pixels, 0 = sem)", Range(0, 3)) = 1
        _OutlineDarken ("Escurecer o contorno", Range(0, 1)) = 0.35
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
    TEXTURE2D(_SideMap); SAMPLER(sampler_SideMap);

    // Mesmo bloco em todos os passes, para o SRP Batcher
    CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST;
        float4 _BaseMap_TexelSize;
        half4 _BaseColor;
        half _Cutoff;
        half _Bands;
        half4 _ShadowTint;
        half _Ambient;
        float4 _SideMap_TexelSize;
        float _UseSideMap;
        float _WorldTile;
        float _TilePixelsPerMeter;
        float _OutlineWidth;
        half _OutlineDarken;
    CBUFFER_END

    // UV normal do modelo, ou ladrilho no mundo (chão e paredões sem emendas).
    // No ladrilho, a face é projetada pelo eixo mais próximo da normal (de cima, da frente ou do lado).
    float2 GetUV(float2 meshUV, float3 positionWS, float3 normalWS)
    {
        if (_WorldTile > 0.5)
        {
            float3 a = abs(normalWS);
            float2 plane = positionWS.xz;
            if (a.y < 0.5) plane = a.x > a.z ? positionWS.zy : positionWS.xy;
            return plane * _TilePixelsPerMeter * _BaseMap_TexelSize.xy;
        }
        return meshUV * _BaseMap_ST.xy + _BaseMap_ST.zw;
    }

    half4 SampleAlbedo(float2 uv, float3 normalWS)
    {
        // Laterais (paredões) com outra textura, se houver
        if (_WorldTile > 0.5 && _UseSideMap > 0.5 && abs(normalWS.y) < 0.5)
        {
            float2 sideUV = uv / _BaseMap_TexelSize.xy * _SideMap_TexelSize.xy;
            return SAMPLE_TEXTURE2D(_SideMap, sampler_SideMap, sideUV) * _BaseColor;
        }
        return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv) * _BaseColor;
    }

    // Arredonda a luz para cima, em _Bands degraus
    half Band(half value)
    {
        return ceil(saturate(value) * _Bands - 0.01h) / _Bands;
    }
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
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fogFactor : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.uv = input.uv;
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i, bool frontFace : SV_IsFrontFace) : SV_Target
            {
                half4 albedo = SampleAlbedo(GetUV(i.uv, i.positionWS, i.normalWS), i.normalWS);
                clip(albedo.a - _Cutoff);

                half3 n = normalize(i.normalWS);
                if (!frontFace) n = -n; // folhas de duas faces

                // Sol: luz e sombra juntas, depois em faixas
                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light sun = GetMainLight(shadowCoord);
                half sunAmount = Band(saturate(dot(n, sun.direction)) * sun.shadowAttenuation);

                // Sombra puxada para o roxo/azul (paleta ukiyo-e), luz com a cor do sol
                half3 shadowColor = _ShadowTint.rgb * _Ambient + SampleSH(n) * 0.25h;
                half3 lit = lerp(shadowColor, sun.color, sunAmount);

                // Luzes pontuais (lanternas), também em faixas
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalWS = n;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light l = GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1));
                    half amount = saturate(dot(n, l.direction) * 0.5h + 0.5h) * l.distanceAttenuation * l.shadowAttenuation;
                    // Arredonda para baixo: a luz some nas bordas e forma anéis em volta da lanterna
                    lit += l.color * (floor(saturate(amount) * _Bands * 2) / (_Bands * 2));
                LIGHT_LOOP_END

                half3 color = albedo.rgb * lit;
                color = MixFog(color, i.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        // Contorno: o modelo é desenhado de novo, por dentro e um pouco "inflado" na tela
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float3 normalCS = mul((float3x3)UNITY_MATRIX_VP, normalWS);
                float2 offset = normalize(normalCS.xy + 1e-5) * (2.0 / _ScreenParams.xy) * _OutlineWidth;
                o.positionCS = p.positionCS;
                o.positionCS.xy += offset * p.positionCS.w;
                o.positionWS = p.positionWS;
                o.uv = input.uv;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                if (_OutlineWidth <= 0) discard;
                half4 albedo = SampleAlbedo(GetUV(i.uv, i.positionWS, i.normalWS), i.normalWS);
                clip(albedo.a - _Cutoff);
                return half4(albedo.rgb * _OutlineDarken * _ShadowTint.rgb, 1);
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
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection)));
                o.positionWS = positionWS;
                o.uv = input.uv;
                o.normalWS = normalWS;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                clip(SampleAlbedo(GetUV(i.uv, i.positionWS, i.normalWS), i.normalWS).a - _Cutoff);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.uv = input.uv;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                clip(SampleAlbedo(GetUV(i.uv, i.positionWS, i.normalWS), i.normalWS).a - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
    }
}
