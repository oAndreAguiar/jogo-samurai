// Raios de luz (god rays) no estilo "pixel art 3D".
// Várias camadas horizontais empilhadas (GodRaysVolume) leem o mapa de sombra do sol na própria altura:
// onde o sol passa, a camada soma um pouco de luz; onde uma árvore ou casa bloqueia, não soma nada.
// Somadas, as camadas formam feixes inclinados na direção do sol, com borda dura (sem raymarching).
// Um ruído esticado ao longo da direção da luz quebra a luz em faixas, como sol entrando pelas nuvens.
Shader "JogoJapones/GodRays"
{
    Properties
    {
        _Color ("Cor da luz", Color) = (1, 0.85, 0.6, 1)
        _Intensity ("Intensidade de cada camada", Range(0, 0.2)) = 0.03
        _BeamScale ("Largura das faixas (m)", Float) = 3
        _BeamThreshold ("Quanto da área tem faixa", Range(0, 1)) = 0.45
        _BeamSpeed ("Velocidade das faixas", Float) = 0.15
        _TopFade ("Altura onde some (m)", Float) = 8
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Name "GodRays"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Intensity;
                float _BeamScale;
                half _BeamThreshold;
                float _BeamSpeed;
                float _TopFade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                return o;
            }

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            // Ruído suave simples (value noise)
            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3 - 2 * f);
                float a = Hash(i);
                float b = Hash(i + float2(1, 0));
                float c = Hash(i + float2(0, 1));
                float d = Hash(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half lit = sun.shadowAttenuation;

                // Faixas: ruído medido num plano perpendicular à luz, então cada faixa
                // se estende na direção do sol (fica igual ao longo do raio)
                float3 l = sun.direction;
                float3 t = normalize(cross(l, float3(0, 1, 0.001)));
                float3 b = cross(l, t);
                float2 p = float2(dot(i.positionWS, t), dot(i.positionWS, b)) / _BeamScale;
                p.x += _Time.y * _BeamSpeed;
                float beam = Noise(p * float2(1, 0.35)) * 0.7 + Noise(p * 2.3) * 0.3;
                beam = step(1 - _BeamThreshold, beam); // borda dura, combina com o pixel

                // Some perto do topo, para não ter um "teto" visível
                half fade = saturate(1 - i.positionWS.y / _TopFade);

                return half4(_Color.rgb * sun.color * (lit * beam * fade * _Intensity), 0);
            }
            ENDHLSL
        }
    }
}
