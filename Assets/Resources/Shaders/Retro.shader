Shader "PlayBarn/Retro"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZTest Always
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Bayer.hlsl"

            float4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float4 source = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, input.texcoord);
                float3 displayColor = LinearToSRGB(saturate(source.rgb));
                float offset = BarnBayer4x4((uint2)input.positionCS.xy) * (0.125 / 127.0);
                float3 levels = floor(saturate(displayColor + offset) * 127.0 + 0.5) / 127.0;
                return float4(SRGBToLinear(levels), source.a);
            }
            ENDHLSL
        }
    }
}
