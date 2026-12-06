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
            TEXTURE2D(_BarnAtlas);
            SAMPLER(sampler_BarnAtlas);
            float4 _BarnBounds;
            float4 _BarnPower;
            float4 _BarnWingBounds[4];

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Repeat;
                float _WorldUV;
                float _Glow;
                float _Shine;
                float _VertexColors;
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
                float shifted = saturate(brightness + BarnBayer4x4(pixel) * 0.018);
                float band = min(3.0, floor(sqrt(shifted) * 4.0));
                float threshold = (band + 1.0) / 4.0;
                threshold *= threshold;
                float transition = smoothstep(threshold - 0.02, threshold, shifted) * step(band, 2.0);
                float level = (band + transition + 0.55) / 4.0;
                return light * (max(0.045, level * level) / max(0.001, brightness));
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

                float2 mapUV = saturate((input.positionWS.xz - _BarnBounds.xy) * _BarnBounds.zw);
                half3 baked = SAMPLE_TEXTURE2D(_BarnAtlas, sampler_BarnAtlas, mapUV).rgb;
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
                half facing = 0.68h + 0.24h * saturate(normal.y) + 0.1h * abs(normal.z);
                half contact = lerp(0.55h, 1.0h, saturate((input.positionWS.y + 0.06) * 2.3 + normal.y));
                half3 light = (half3(0.060h, 0.063h, 0.060h) + baked * power * 1.85h) * facing * contact;
                half3 specular = 0;
                half3 viewDirection = normalize(GetWorldSpaceViewDir(input.positionWS));

                #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
                for (uint index = 0u; index < lightCount; ++index)
                {
                    Light local = GetAdditionalLight(index, input.positionWS);
                    half ndotl = saturate(dot(normal, local.direction));
                    half3 energy = local.color * local.distanceAttenuation * local.shadowAttenuation;
                    light += energy * (0.12h + 0.88h * ndotl);
                    half3 halfAngle = normalize(local.direction + viewDirection);
                    specular += energy * pow(saturate(dot(normal, halfAngle)), 19.0h) * ndotl * _Shine;
                }
                #endif

                half3 result = baseColor * (BandLighting(light, (uint2)input.positionCS.xy) + _Glow) + specular;
                return half4(MixFog(result, input.fog), vertexTint.a);
            }
            ENDHLSL
        }
    }
}
