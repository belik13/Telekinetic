// Telekinetic — gravity field glow.
// Renders the inside of a sphere wrapped around a held asteroid: a fresnel rim
// that fades towards the centre, plus a sample from the scene colour texture
// distorted by the surface normal, giving a soft "space warp" refraction.
Shader "Telekinetic/GrabFieldGlow"
{
    Properties
    {
        _Color              ("Tint",                Color)            = (0.4, 0.9, 1.0, 1.0)
        _FresnelPower       ("Fresnel Power",       Range(0.1, 8))    = 2.5
        _Intensity          ("Glow Intensity",      Range(0, 5))      = 2.0
        _RefractionStrength ("Refraction Strength", Range(0, 0.2))    = 0.05
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline"   = "UniversalPipeline"
            "RenderType"       = "Transparent"
            "Queue"            = "Transparent"
            "IgnoreProjector"  = "True"
        }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }

            ZWrite Off
            Cull Back
            Blend SrcAlpha One

            HLSLPROGRAM
            #pragma vertex   vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS    : TEXCOORD0;
                float3 viewDirWS   : TEXCOORD1;
                float4 screenPos   : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float  _FresnelPower;
                float  _Intensity;
                float  _RefractionStrength;
            CBUFFER_END

            TEXTURE2D_X(_CameraOpaqueTexture);
            SAMPLER(sampler_CameraOpaqueTexture);

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(positionWS);
                OUT.normalWS    = normalize(TransformObjectToWorldNormal(IN.normalOS));
                OUT.viewDirWS   = normalize(GetWorldSpaceViewDir(positionWS));
                OUT.screenPos   = ComputeScreenPos(OUT.positionHCS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(IN.viewDirWS);
                float NdotV = saturate(dot(N, V));
                float fresnel = pow(1.0 - NdotV, _FresnelPower);

                // Screen-space refraction: nudge the UV by the surface normal.
                float2 screenUV = IN.screenPos.xy / IN.screenPos.w;
                float2 distortion = N.xy * _RefractionStrength;
                half3 sceneColor = SAMPLE_TEXTURE2D_X(_CameraOpaqueTexture,
                                                     sampler_CameraOpaqueTexture,
                                                     screenUV + distortion).rgb;

                half3 emission = _Color.rgb * fresnel * _Intensity;
                half  alpha    = saturate(fresnel * _Color.a + 0.05);

                // Blend the distorted scene colour with the fresnel rim glow.
                half3 finalRgb = sceneColor + emission;
                return half4(finalRgb * alpha, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
