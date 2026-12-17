Shader "Custom/StylizedGrassGround"
{
    Properties
    {
        _ColorA ("Main Grass", Color) = (0.28, 0.56, 0.24, 1)
        _ColorB ("Sunlit Patch", Color) = (0.40, 0.68, 0.28, 1)
        _ColorDark ("Grass Detail / Shade", Color) = (0.19, 0.42, 0.17, 1)

        [Header(Stylized Patches)]
        _PatchScale ("Patch Scale", Range(0.05, 0.5)) = 0.16
        _PatchSoftness ("Patch Edge Softness", Range(0.01, 0.25)) = 0.04

        [Header(LowPoly Facets)]
        _FacetScale ("Facet Scale", Range(0.2, 3.0)) = 0.85
        _FacetStrength ("Facet Contrast", Range(0.0, 0.35)) = 0.14

        [Header(Crisp Grass Grain)]
        _TuftScale ("Grass Grain Scale", Range(1.0, 6.0)) = 3.2
        _TuftStrength ("Grass Grain Strength", Range(0.0, 0.4)) = 0.18
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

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

            CBUFFER_START(UnityPerMaterial)
                half4 _ColorA;
                half4 _ColorB;
                half4 _ColorDark;
                float _PatchScale;
                float _PatchSoftness;
                float _FacetScale;
                float _FacetStrength;
                float _TuftScale;
                float _TuftStrength;
            CBUFFER_END

            float Hash21(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453123);
            }

            float2 Hash22(float2 p)
            {
                p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
                return frac(sin(p) * 43758.5453123);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float VoronoiCellHash(float2 p)
            {
                float2 n = floor(p);
                float2 f = frac(p);

                float minDist = 8.0;
                float2 bestCell = float2(0.0, 0.0);

                for (int y = -1; y <= 1; y++)
                {
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 neighbor = float2((float)x, (float)y);
                        float2 cellPoint = Hash22(n + neighbor);
                        float2 diff = neighbor + cellPoint - f;
                        float dist = dot(diff, diff);
                        if (dist < minDist)
                        {
                            minDist = dist;
                            bestCell = n + neighbor;
                        }
                    }
                }

                return Hash21(bestCell);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);

                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float patchN = ValueNoise(IN.positionWS.xz * _PatchScale);
                float patchMask = smoothstep(0.5 - _PatchSoftness, 0.5 + _PatchSoftness, patchN);
                half3 baseColor = lerp(_ColorA.rgb, _ColorB.rgb, patchMask);

                float facet = VoronoiCellHash(IN.positionWS.xz * _FacetScale);
                baseColor *= 1.0 + (facet - 0.5) * _FacetStrength;

                float2 tuftUV = float2(IN.positionWS.x * _TuftScale * 1.6, IN.positionWS.z * _TuftScale * 0.85);
                float tuftN = ValueNoise(tuftUV);
                float tuftMask = step(0.68, tuftN);
                baseColor = lerp(baseColor, _ColorDark.rgb, tuftMask * _TuftStrength);

                float3 normalWS = normalize(IN.normalWS);
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                half NdotL = saturate(dot(normalWS, mainLight.direction));
                half3 diffuse = mainLight.color * (NdotL * mainLight.shadowAttenuation);
                half3 ambient = SampleSH(normalWS);

                half3 color = baseColor * (ambient + diffuse);
                color = MixFog(color, IN.fogFactor);

                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}