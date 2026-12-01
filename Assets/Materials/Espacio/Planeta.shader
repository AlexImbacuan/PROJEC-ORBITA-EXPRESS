Shader "Orbita/Planeta"
{
    Properties
    {
        _BaseMap("Planeta", 2D) = "white" {}
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
            "RenderType" = "Opaque"
        }

        Cull Back
        ZWrite On

        Pass
        {
            Name "Planeta"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.positionOS = input.positionOS.xyz;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // La esfera de Unity tiene radio 0.5. Se proyecta la zona de tierra
                // de la foto (la izquierda) sobre todo el disco, sin el vacío negro.
                float2 disco = input.positionOS.xy / 0.5 + 0.5;
                float2 uv = float2(lerp(0.05, 0.62, disco.x), lerp(0.08, 0.92, disco.y));
                half3 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb;

                float3 normal = normalize(input.normalWS);
                float3 luz = normalize(float3(-0.35, 0.55, -0.75));
                float luzDifusa = saturate(dot(normal, luz)) * 0.72 + 0.28;
                color *= luzDifusa;

                float3 vista = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float borde = pow(1.0 - saturate(dot(normal, vista)), 2.8);
                color = lerp(color, half3(0.45, 0.78, 1.0), borde * 0.8);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
