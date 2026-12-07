Shader "PlayBarn/ReelScreen"
{
    Properties
    {
        _BaseMap ("Tape image", 2D) = "black" {}
        _TapeTime ("Tape clock", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            float _TapeTime;

            struct Attributes { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.position = TransformObjectToHClip(input.position.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float scanline = floor(uv.y * 144.0);
                float wobble = sin(scanline * 0.17 + _TapeTime * 1.1) * 0.002;
                half3 raw = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, saturate(uv + float2(wobble, 0))).rgb;
                half gray = dot(raw, half3(0.25, 0.60, 0.15));
                half scan = lerp(0.77, 1.0, step(0.5, frac(scanline * 0.5)));
                half edge = saturate(1.18 - length((uv - 0.5) * 1.5));
                return half4(lerp(raw, gray * half3(0.98, 1.10, 0.93), 0.38) * scan * edge + 0.012, 1);
            }
            ENDHLSL
        }
    }
}
