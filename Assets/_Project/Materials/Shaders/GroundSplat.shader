// Chão da vila: grama, terra e pedra ladrilhados em coordenadas do mundo (sem emendas por rua)
// e escolhidos por uma máscara do mapa (R = terra, G = pedra). As bordas das ruas ficam
// serrilhadas no tamanho do pixel da arte, com uma faixa mais escura, como na folha do cenário.
Shader "JogoJapones/GroundSplat"
{
    Properties
    {
        _GrassTex ("Grama", 2D) = "white" {}
        _DirtTex ("Terra", 2D) = "white" {}
        _StoneTex ("Pedra", 2D) = "white" {}
        _MaskTex ("Máscara (R terra, G pedra)", 2D) = "black" {}
        _NoiseTex ("Ruído das bordas", 2D) = "gray" {}
        _PixelsPerMeter ("Pixels da arte por metro", Float) = 44
        _MapRect ("Área da máscara (x min, z min, largura, profundidade)", Vector) = (-50, -50, 100, 100)
        _NoiseScale ("Tamanho do ruído (m)", Float) = 6
        _EdgeNoise ("Força do ruído na borda", Range(0, 0.5)) = 0.22
        _EdgeBand ("Largura da faixa escura", Range(0, 0.3)) = 0.08
        _EdgeDarken ("Escurecer a borda", Range(0, 1)) = 0.82
        _Bands ("Faixas de luz (visual pixel art 3D)", Range(1, 6)) = 3
        _ShadowTint ("Cor da sombra", Color) = (0.42, 0.40, 0.66, 1)
        _Ambient ("Luz ambiente na sombra", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_GrassTex); SAMPLER(sampler_GrassTex);
            TEXTURE2D(_DirtTex);  SAMPLER(sampler_DirtTex);
            TEXTURE2D(_StoneTex); SAMPLER(sampler_StoneTex);
            TEXTURE2D(_MaskTex);  SAMPLER(sampler_MaskTex);
            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _GrassTex_TexelSize;
                float4 _DirtTex_TexelSize;
                float4 _StoneTex_TexelSize;
                float _PixelsPerMeter;
                float4 _MapRect;
                float _NoiseScale;
                float _EdgeNoise;
                float _EdgeBand;
                float _EdgeDarken;
                half _Bands;
                half4 _ShadowTint;
                half _Ambient;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fogFactor : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            // Ladrilho no mundo: um texel da textura = 1 pixel da arte (1 / _PixelsPerMeter m)
            float2 TileUV(float2 worldXZ, float4 texelSize)
            {
                return worldXZ * _PixelsPerMeter * texelSize.xy;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // Posição presa à grade de pixels da arte: bordas serrilhadas, sem borrão
                float2 xz = (floor(i.positionWS.xz * _PixelsPerMeter) + 0.5) / _PixelsPerMeter;

                float2 maskUV = (xz - _MapRect.xy) / _MapRect.zw;
                half2 mask = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, maskUV).rg;
                half noise = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, xz / _NoiseScale).r - 0.5h;
                mask += noise * _EdgeNoise;

                half3 grass = SAMPLE_TEXTURE2D(_GrassTex, sampler_GrassTex, TileUV(xz, _GrassTex_TexelSize)).rgb;
                half3 dirt = SAMPLE_TEXTURE2D(_DirtTex, sampler_DirtTex, TileUV(xz, _DirtTex_TexelSize)).rgb;
                half3 stone = SAMPLE_TEXTURE2D(_StoneTex, sampler_StoneTex, TileUV(xz, _StoneTex_TexelSize)).rgb;

                half3 albedo = grass;
                if (mask.r > 0.5h)
                {
                    albedo = dirt;
                    if (mask.r < 0.5h + _EdgeBand) albedo *= _EdgeDarken; // beirada da terra
                }
                if (mask.g > 0.5h)
                {
                    albedo = stone;
                    if (mask.g < 0.5h + _EdgeBand) albedo *= _EdgeDarken; // meio-fio da pedra
                }

                // Luz do visual pixel art 3D (igual ao PixelToon): sol em faixas, sombra puxada
                // para a cor da sombra (roxo/azul) e lanternas em anéis
                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light sun = GetMainLight(shadowCoord);
                half3 n = normalize(i.normalWS);
                half sunAmount = saturate(dot(n, sun.direction)) * sun.shadowAttenuation;
                sunAmount = ceil(sunAmount * _Bands - 0.01h) / _Bands;
                half3 shadowColor = _ShadowTint.rgb * _Ambient + SampleSH(n) * 0.25h;
                half3 light = lerp(shadowColor, sun.color, sunAmount);

                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalWS = n;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light l = GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1));
                    half amount = saturate(dot(n, l.direction) * 0.5h + 0.5h) * l.distanceAttenuation;
                    light += l.color * (floor(saturate(amount) * _Bands * 2) / (_Bands * 2));
                LIGHT_LOOP_END

                half3 color = albedo * light;
                color = MixFog(color, i.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 DepthVert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half DepthFrag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
