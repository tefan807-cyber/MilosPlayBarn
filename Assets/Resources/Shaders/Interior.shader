Shader "PlayBarn/Interior"
{
    Properties
    {
        _BaseMap ("Surface", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Repeat ("World texture scale", Float) = 1
        _WorldUV ("World-space UVs", Float) = 1
        _Glow ("Self illumination", Float) = 0
        _Shine ("Specular", Range(0,1)) = 0.06
        _VertexColors ("Use vertex color", Float) = 0
        _NormalRoughnessMap ("Normal RGB / Roughness A", 2D) = "bump" {}
        _SurfaceDetail ("Use surface detail map", Float) = 0
        _Smoothness ("Smoothness", Range(0.2,0.4)) = 0.28
        _Metallic ("Metallic", Range(0,1)) = 0
        [HideInInspector] _AlertEmission ("Alert eye emission", Vector) = (0,0,0,0)
        [HideInInspector] _SrcBlend ("Source blend", Float) = 1
        [HideInInspector] _DstBlend ("Destination blend", Float) = 0
        [HideInInspector] _DepthWrite ("Depth write", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Interior"
            Tags { "LightMode"="UniversalForward" }

            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_DepthWrite]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Bayer.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_NormalRoughnessMap);
            SAMPLER(sampler_NormalRoughnessMap);
            TEXTURE2D(_BarnAtlas);
            SAMPLER(sampler_BarnAtlas);
            TEXTURE2D(_BarnAnnexAtlas);
            float4 _BarnAnnexBounds;
            float4 _BarnAnnexOrigin;
            float _BarnAnnexPower;
            float4 _BarnBounds;
            float4 _BarnAtlasSlices;
            float4 _BarnAmbient;
            float4 _BarnPower;
            float4 _BarnWingBounds[4];

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Repeat;
                float _WorldUV;
                float _Glow;
                float _Shine;
                float _VertexColors;
                float _SurfaceDetail;
                float _Smoothness;
                float _Metallic;
                float4 _AlertEmission;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half fog : TEXCOORD3;
                half4 color : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                output.color = input.color;
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half3 BandLighting(half3 light, uint2 pixel)
            {
                float brightness = max(light.r, max(light.g, light.b));
                // Packing more bands into the low end preserves the shape of the practical pools.
                float shifted = saturate(brightness + BarnBayer4x4(pixel) * 0.008);
                float band = min(3.0, floor(sqrt(shifted) * 4.0));
                float threshold = (band + 1.0) / 4.0;
                threshold *= threshold;
                float transition = smoothstep(threshold - 0.02, threshold, shifted) * step(band, 2.0);
                float level = (band + transition + 0.55) / 4.0;
                return light * (max(0.007, level * level) / max(0.001, brightness));
            }

            half3 SampleIrradiance(float3 position, bool annex)
            {
                float4 bounds = annex ? _BarnAnnexBounds : _BarnBounds;
                float2 coordinate = annex ? _BarnAnnexOrigin.xy - position.xz : position.xz;
                float2 uv = saturate((coordinate - bounds.xy) * bounds.zw);
                float slice = clamp((position.y - _BarnAtlasSlices.x) * _BarnAtlasSlices.y, 0, _BarnAtlasSlices.z - 1);
                float bottom = floor(slice);
                float top = min(bottom + 1, _BarnAtlasSlices.z - 1);
                // Clamp inside each band so bilinear taps never sample its neighbor.
                float v = lerp(_BarnAtlasSlices.w, 1 - _BarnAtlasSlices.w, uv.y);
                float2 low = float2(uv.x, (bottom + v) / _BarnAtlasSlices.z);
                float2 high = float2(uv.x, (top + v) / _BarnAtlasSlices.z);
                if (annex)
                    return lerp(SAMPLE_TEXTURE2D(_BarnAnnexAtlas, sampler_BarnAtlas, low).rgb,
                                SAMPLE_TEXTURE2D(_BarnAnnexAtlas, sampler_BarnAtlas, high).rgb, frac(slice));
                half3 lower = SAMPLE_TEXTURE2D(_BarnAtlas, sampler_BarnAtlas, low).rgb;
                half3 upper = SAMPLE_TEXTURE2D(_BarnAtlas, sampler_BarnAtlas, high).rgb;
                return lerp(lower, upper, frac(slice));
            }

            half3 DetailedNormal(float3 position, float3 normal, float2 uv, half3 detail)
            {
                // Derivatives build the surface basis for both projected tiles and mesh UVs.
                float3 dx = ddx(position);
                float3 dy = ddy(position);
                float2 du = ddx(uv);
                float2 dv = ddy(uv);
                float3 tangent = cross(dy, normal) * du.x + cross(normal, dx) * dv.x;
                float3 bitangent = cross(dy, normal) * du.y + cross(normal, dx) * dv.y;
                float scale = rsqrt(max(1e-8, max(dot(tangent, tangent), dot(bitangent, bitangent))));
                return normalize(normal * max(0.1h, detail.z) + scale * (detail.x * tangent + detail.y * bitangent));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half3 normal = normalize(input.normalWS);
                half3 axis = abs(normal);
                float2 projected = axis.y > 0.62 ? input.positionWS.xz :
                                   (axis.x > axis.z ? input.positionWS.zy : input.positionWS.xy);
                float2 uv = lerp(input.uv, projected * _Repeat, _WorldUV);
                half3 baseColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb * _BaseColor.rgb;
                half4 vertexTint = lerp(half4(1, 1, 1, 1), input.color, _VertexColors);
                baseColor *= vertexTint.rgb;
                baseColor *= lerp(0.55, 1.0, saturate(input.positionWS.y / 1.4));

                half smoothness = _Smoothness;
                if (_SurfaceDetail > 0.5)
                {
                    half4 material = SAMPLE_TEXTURE2D(_NormalRoughnessMap, sampler_NormalRoughnessMap, uv);
                    normal = DetailedNormal(input.positionWS, normal, uv, material.rgb * 2 - 1);
                    smoothness = clamp(1 - material.a, 0.20h, 0.40h);
                }
                BRDFData response;
                half alpha = vertexTint.a;
                InitializeBRDFData(baseColor, _Metallic, half3(0.04h, 0.04h, 0.04h), smoothness, alpha, response);
                bool annex = _BarnAnnexOrigin.w > 0.5 && input.positionWS.z < _BarnAnnexOrigin.z;
                half3 baked = SampleIrradiance(input.positionWS, annex);
                half power = _BarnPower.x;
                [unroll] for (int wing = 0; wing < 4; ++wing)
                {
                    float4 bounds = _BarnWingBounds[wing];
                    if (all(input.positionWS.xz >= bounds.xy) && all(input.positionWS.xz <= bounds.zw))
                    {
                        power = _BarnPower[wing];
                        break;
                    }
                }
                power = annex ? _BarnAnnexPower : power;
                half facing = 0.68h + 0.24h * saturate(normal.y) + 0.1h * abs(normal.z);
                half contact = lerp(0.55h, 1.0h, saturate((input.positionWS.y + 0.06) * 2.3 + normal.y));
                bool narrowHall = _BarnAnnexOrigin.w > 0.5 && input.positionWS.z > -13.05 &&
                    input.positionWS.z < -7.10 && input.positionWS.x > 0.69 && input.positionWS.x < 3.43;
                bool arcadeAisle = annex && abs(input.positionWS.x - _BarnAnnexOrigin.x) < 10.9 &&
                    input.positionWS.z < -19 && input.positionWS.z > -36 && input.positionWS.y < 3.18;
                bool practicalOnly = narrowHall || arcadeAisle;
                half3 ambient = practicalOnly ? half3(0, 0, 0) : _BarnAmbient.rgb;
                half bakedGain = practicalOnly ? 0.0h : 0.025h;
                half3 light = (ambient + baked * power * bakedGain) * facing * contact;
                half3 specular = 0;
                half3 viewDirection = normalize(GetWorldSpaceViewDir(input.positionWS));

                #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
                for (uint index = 0u; index < lightCount; ++index)
                {
                    Light local = GetAdditionalLight(index, input.positionWS);
                    half ndotl = saturate(dot(normal, local.direction));
                    half3 energy = min(local.color * local.distanceAttenuation * local.shadowAttenuation, 1.55h);
                    light += energy * (0.08h + 0.92h * ndotl);
                    half lobe = min(DirectBRDFSpecular(response, normal, local.direction, viewDirection), 6.0h);
                    specular += energy * response.specular * lobe * ndotl * (0.22h + _Shine);
                }
                #endif

                half3 fill = lerp(light, BandLighting(light, (uint2)input.positionCS.xy), 0.32h);
                half3 result = (response.diffuse + response.specular * 0.24h) * fill + baseColor * _Glow + specular;
                result = result * (1 - _AlertEmission.a) + _AlertEmission.rgb;
                return half4(MixFog(result, input.fog), vertexTint.a);
            }
            ENDHLSL
        }
    }
}
